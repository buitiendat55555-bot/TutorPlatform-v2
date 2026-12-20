# Ghép trang bìa mẫu của khoa vào báo cáo do xuat-word.mjs sinh ra (bìa + phụ bìa giống hệt bìa).
#   python ghep-bia.py <bao-cao.docx> <Trang-bia-DACN.docx>
# Lấy NGUYÊN VĂN XML phần thân của mẫu (bảng logo, các dòng chữ, cỡ chữ) và thuộc tính trang của mẫu (lề, viền
# "thinThickSmallGap"), thay cho hai đoạn đánh dấu §BIA_MAU_1§ / §BIA_MAU_2§. Style "Normal" của mẫu được chép
# thành style riêng "BiaMau" để không bị style Normal của báo cáo (13 pt, dãn 1,5) đè lên. Chỉ dùng thư viện chuẩn.
import re
import sys
import zipfile

sys.stdout.reconfigure(encoding="utf-8")

out_path, tpl_path = sys.argv[1], sys.argv[2]

with zipfile.ZipFile(tpl_path) as z:
    tpl_doc = z.read("word/document.xml").decode("utf-8")
    tpl_styles = z.read("word/styles.xml").decode("utf-8")
    tpl_rels = z.read("word/_rels/document.xml.rels").decode("utf-8")
    image_targets = dict(re.findall(r'Id="(rId\d+)"[^>]*Target="(media/[^"]+)"', tpl_rels))
    images = {rid: z.read("word/" + t) for rid, t in image_targets.items()}

body = re.search(r"<w:body>(.*)</w:body>", tpl_doc, re.S).group(1)
sect = re.search(r"<w:sectPr>.*</w:sectPr>\s*$", body, re.S).group(0)
content = body[: body.rindex("<w:sectPr>")]
content = content.replace('<w:pStyle w:val="Normal"/>', '<w:pStyle w:val="BiaMau"/>')

normal = re.search(r'<w:style w:type="paragraph" w:styleId="Normal">(.*?)</w:style>', tpl_styles, re.S).group(1)
normal = re.sub(r"<w:name w:val=\"Normal\"/>", '<w:name w:val="Bia Mau"/>', normal).replace("<w:qFormat/>", "")
# Mẫu không có khoảng cách trước/sau đoạn: ghi rõ để không thừa hưởng mặc định của báo cáo.
# (mẫu không đặt dãn dòng mặc định = đơn; báo cáo mặc định 1,5 nên phải ghi rõ, nếu không bìa tràn sang trang 2).
normal = normal.replace("<w:pPr>", '<w:pPr><w:spacing w:before="0" w:after="0" w:line="240" w:lineRule="auto"/>', 1)
bia_style = f'<w:style w:type="paragraph" w:customStyle="1" w:styleId="BiaMau">{normal}</w:style>'

with zipfile.ZipFile(out_path) as z:
    entries = {n: z.read(n) for n in z.namelist()}

doc = entries["word/document.xml"].decode("utf-8")
rels = entries["word/_rels/document.xml.rels"].decode("utf-8")
styles = entries["word/styles.xml"].decode("utf-8")
types = entries["[Content_Types].xml"].decode("utf-8")

# Ảnh của mẫu: thêm vào media với id riêng.
rid_map = {}
for i, (rid, data) in enumerate(images.items(), 1):
    ext = image_targets[rid].rsplit(".", 1)[-1]
    new_rid = f"rIdBiaMau{i}"
    entries[f"word/media/bia-mau-{i}.{ext}"] = data
    rels = rels.replace(
        "</Relationships>",
        f'<Relationship Id="{new_rid}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/bia-mau-{i}.{ext}"/></Relationships>',
    )
    if f'Extension="{ext}"' not in types:
        mime = "image/jpeg" if ext in ("jpg", "jpeg") else f"image/{ext}"
        types = types.replace("<Types ", "<Types ", 1).replace(
            "</Types>", f'<Default Extension="{ext}" ContentType="{mime}"/></Types>'
        )
    rid_map[rid] = new_rid
for old, new in rid_map.items():
    content = content.replace(f'r:embed="{old}"', f'r:embed="{new}"')

for n in (1, 2):
    copy = re.sub(r'(<wp:docPr|<pic:cNvPr) id="(\d+)"', lambda m: f'{m.group(1)} id="{9000 + n * 10 + int(m.group(2))}"', content)
    marker = re.search(r"<w:p>(?:(?!<w:p>).)*?§BIA_MAU_%d§.*?</w:p>" % n, doc, re.S)
    if not marker:
        sys.exit(f"không thấy dấu §BIA_MAU_{n}§")
    doc = doc[: marker.start()] + copy + f"<w:p><w:pPr>{sect}</w:pPr></w:p>" + doc[marker.end() :]

if "§BIA_MAU" in doc:
    sys.exit("còn sót dấu bìa")
styles = styles.replace("</w:styles>", bia_style + "</w:styles>")

entries["word/document.xml"] = doc.encode("utf-8")
entries["word/_rels/document.xml.rels"] = rels.encode("utf-8")
entries["word/styles.xml"] = styles.encode("utf-8")
entries["[Content_Types].xml"] = types.encode("utf-8")
with zipfile.ZipFile(out_path, "w", zipfile.ZIP_DEFLATED) as z:
    for name in ["[Content_Types].xml"] + [n for n in entries if n != "[Content_Types].xml"]:
        z.writestr(name, entries[name])
print(f"đã ghép bìa mẫu (bìa + phụ bìa) vào {out_path}")
