import java.util.Properties

plugins {
    id("com.android.application")
    // The Flutter Gradle Plugin must be applied after the Android and Kotlin Gradle plugins.
    id("dev.flutter.flutter-gradle-plugin")
}

// google-services.json (Firebase) không commit; có tệp thì bật FCM, không có thì app vẫn build và chạy (không nhận push).
if (file("google-services.json").exists()) {
    apply(plugin = "com.google.gms.google-services")
}

// Khoá ký release: đọc android/key.properties (đã gitignore) hoặc biến môi
// trường TP_KEYSTORE_FILE / TP_KEYSTORE_PASSWORD / TP_KEY_ALIAS / TP_KEY_PASSWORD.
// KHÔNG commit keystore. Xem docs/PROGRESS.md (checklist Giai đoạn 8).
val keyProps = Properties().apply {
    val f = rootProject.file("key.properties")
    if (f.exists()) f.inputStream().use { load(it) }
}

fun signingValue(prop: String, env: String): String? =
    keyProps.getProperty(prop) ?: System.getenv(env)

val releaseStoreFile = signingValue("storeFile", "TP_KEYSTORE_FILE")
val hasReleaseSigning = releaseStoreFile != null &&
    signingValue("storePassword", "TP_KEYSTORE_PASSWORD") != null &&
    signingValue("keyAlias", "TP_KEY_ALIAS") != null &&
    signingValue("keyPassword", "TP_KEY_PASSWORD") != null

// Bản release THỬ TRONG MẠNG LAN (Đợt 13): đặt TP_LAN_HOST=<IP máy chủ demo>
// (chỉ IP nội bộ 10.x / 172.16–31.x / 192.168.x) khi `flutter build apk --release
// --dart-define=LAN_TEST=true --dart-define=API_BASE_URL=http://<IP>:5081`.
// - package đổi thành vn.edu.tutorplatform.lan (cài song song bản thường);
// - sinh network_security_config cho phép cleartext CHỈ tới đúng IP đó (WebView
//   thanh toán cần; dio dùng dart:io không bị cấu hình này chặn).
// Không đặt biến này thì bản release giữ nguyên: chặn cleartext, bắt buộc https.
val lanHost: String? = System.getenv("TP_LAN_HOST")?.trim()?.takeIf { it.isNotEmpty() }
val privateIpv4 = Regex(
    """^(10(\.\d{1,3}){3}|192\.168(\.\d{1,3}){2}|172\.(1[6-9]|2\d|3[01])(\.\d{1,3}){2})$"""
)
if (lanHost != null && !privateIpv4.matches(lanHost)) {
    throw GradleException("TP_LAN_HOST phải là IPv4 nội bộ (10.x, 172.16–31.x, 192.168.x), nhận: $lanHost")
}
val lanDir = layout.buildDirectory.dir("generated/lan-test").get().asFile
if (lanHost != null) {
    val xml = File(lanDir, "res/xml/network_security_config.xml")
    xml.parentFile.mkdirs()
    xml.writeText(
        """
        <?xml version="1.0" encoding="utf-8"?>
        <!-- Sinh tự động cho bản release thử LAN (TP_LAN_HOST). Không commit. -->
        <network-security-config>
            <domain-config cleartextTrafficPermitted="true">
                <domain includeSubdomains="false">$lanHost</domain>
                <domain includeSubdomains="false">10.0.2.2</domain>
            </domain-config>
        </network-security-config>
        """.trimIndent() + "\n"
    )
    File(lanDir, "AndroidManifest.xml").writeText(
        """
        <manifest xmlns:android="http://schemas.android.com/apk/res/android"
            xmlns:tools="http://schemas.android.com/tools">
            <application
                android:label="Gia Sư Việt LAN"
                android:networkSecurityConfig="@xml/network_security_config"
                tools:replace="android:label" />
        </manifest>
        """.trimIndent() + "\n"
    )
}

android {
    namespace = "vn.edu.tutorplatform"
    compileSdk = flutter.compileSdkVersion
    // NDK cài sẵn trên máy dev; Flutter mặc định đòi 28.2 mà máy chỉ có 30.
    ndkVersion = "30.0.16248370"

    compileOptions {
        // flutter_local_notifications (đồng hồ giải lao) cần desugaring cho API java.time trên Android cũ.
        isCoreLibraryDesugaringEnabled = true
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    defaultConfig {
        // TODO: Specify your own unique Application ID (https://developer.android.com/studio/build/application-id.html).
        applicationId = "vn.edu.tutorplatform"
        // You can update the following values to match your application needs.
        // For more information, see: https://flutter.dev/to/review-gradle-config.
        minSdk = 24
        targetSdk = flutter.targetSdkVersion
        // Uses the version code from pubspec.yaml. When using split APKs, 1000 * ABI_VERSION
        // is added automatically by Flutter. (https://developer.android.com/studio/build/configure-apk-splits#configure-APK-versions)
        // You can force using the value of versionCode by specifying the `-P force-version-code-ignoring-abi=true`
        // flag during build.
        versionCode = flutter.versionCode
        versionName = flutter.versionName
    }

    signingConfigs {
        if (hasReleaseSigning) {
            create("release") {
                storeFile = rootProject.file(releaseStoreFile!!)
                storePassword = signingValue("storePassword", "TP_KEYSTORE_PASSWORD")
                keyAlias = signingValue("keyAlias", "TP_KEY_ALIAS")
                keyPassword = signingValue("keyPassword", "TP_KEY_PASSWORD")
            }
        }
    }

    // Đợt 13: APK được cài tay (GitHub Releases, thử LAN), không qua Play Store
    // ⇒ nén thư viện native (.so: WebRTC, Flutter engine, mã Dart) trong APK để
    // file tải về nhỏ hơn. Đổi lại Android giải nén .so khi cài (tốn thêm chỗ
    // trên máy một chút).
    packaging {
        jniLibs {
            useLegacyPackaging = true
        }
    }

    buildTypes {
        // Đợt 19 (quay video): cài HAI bản tác tử quay video lên cùng một máy ảo (gia sư + học viên chạy song song
        // trên hai màn hình của máy ảo) ⇒ cần hậu tố package khác nhau. Chỉ bản debug, chỉ khi đặt biến môi trường;
        // build thường không đổi.
        getByName("debug") {
            System.getenv("TP_APP_ID_SUFFIX")?.takeIf { it.isNotBlank() }?.let { applicationIdSuffix = it }
        }
        release {
            if (lanHost != null) applicationIdSuffix = ".lan"
            // Không có khoá release thì KHÔNG ký bằng khoá debug: build release
            // dừng với lỗi rõ ràng (xem taskGraph bên dưới). Debug không bị ảnh hưởng.
            if (hasReleaseSigning) {
                signingConfig = signingConfigs.getByName("release")
            }
        }
    }
}

// Bản thử LAN: thêm tài nguyên + manifest sinh ở trên vào source set release,
// và profile (đo hiệu năng trên máy ảo với API http://10.0.2.2, Đợt 14).
if (lanHost != null) {
    android.sourceSets.matching { it.name == "release" || it.name == "profile" }.configureEach {
        res.srcDir(File(lanDir, "res"))
        manifest.srcFile(File(lanDir, "AndroidManifest.xml"))
    }
}

kotlin {
    compilerOptions {
        jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
    }
}

flutter {
    source = "../.."
}

dependencies {
    coreLibraryDesugaring("com.android.tools:desugar_jdk_libs:2.1.4")
}

gradle.taskGraph.whenReady {
    val wantsRelease = allTasks.any {
        it.name.contains("Release", ignoreCase = true) &&
            (it.name.startsWith("assemble") || it.name.startsWith("bundle") ||
                it.name.startsWith("package"))
    }
    if (wantsRelease && !hasReleaseSigning) {
        throw GradleException(
            "Thiếu khoá ký release. Tạo android/key.properties (storeFile, " +
                "storePassword, keyAlias, keyPassword) hoặc đặt biến môi trường " +
                "TP_KEYSTORE_FILE, TP_KEYSTORE_PASSWORD, TP_KEY_ALIAS, TP_KEY_PASSWORD. " +
                "Không ký release bằng khoá debug."
        )
    }
}
