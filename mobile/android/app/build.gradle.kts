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

    buildTypes {
        release {
            // Không có khoá release thì KHÔNG ký bằng khoá debug: build release
            // dừng với lỗi rõ ràng (xem taskGraph bên dưới). Debug không bị ảnh hưởng.
            if (hasReleaseSigning) {
                signingConfig = signingConfigs.getByName("release")
            }
        }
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
