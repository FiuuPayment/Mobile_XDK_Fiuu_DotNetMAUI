import java.security.MessageDigest

plugins {
    id("com.android.library")
}

// Fiuu Mobile XDK (Android) version, resolved from JitPack. 3.34.x is published under the "FiuuPayment" group.
val fiuuXdkVersion = "3.34.49"
// SHA-256 of https://jitpack.io/com/github/FiuuPayment/Mobile-XDK-Fiuu_Android_Library/3.34.49/Mobile-XDK-Fiuu_Android_Library-3.34.49.aar
val fiuuXdkSha256 = "658a4ac1370a0c3c70152c7b4febe66bf8d44c27a85b45a416793d8043e7f827"

android {
    namespace = "com.fiuu.xdk.wrapper"
    compileSdk = 36

    defaultConfig {
        minSdk = 26
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
}

dependencies {
    api("com.github.FiuuPayment:Mobile-XDK-Fiuu_Android_Library:$fiuuXdkVersion")
}

// ---------------------------------------------------------------------------
// exportForMaui: copies the Fiuu SDK AAR together with every
// runtime dependency (aar/jar) into ../Fiuu.Maui.Xdk/Platforms/Android/libs, so the
// MAUI library can package them without needing generated C# bindings. (This module has no code of its own.)
// ---------------------------------------------------------------------------
val mauiLibsDir = rootProject.projectDir.resolve("../Fiuu.Maui.Xdk/Platforms/Android/libs")
val exportedLibsHashesFile = rootProject.projectDir.resolve("exported-libs.sha256")

// Artifacts the .NET MAUI app already ships through Xamarin.AndroidX / Xamarin.Kotlin
// NuGet packages. Copying them again would cause duplicate-class errors at dex time.
val providedByMaui = listOf(
    "org.jetbrains.kotlin:kotlin-stdlib",
    "org.jetbrains.kotlin:kotlin-stdlib-jdk7",
    "org.jetbrains.kotlin:kotlin-stdlib-jdk8",
    "org.jetbrains:annotations",
    "com.google.android.material:material",
    "androidx.appcompat:appcompat",
    "androidx.appcompat:appcompat-resources",
    "androidx.constraintlayout:constraintlayout",
    "androidx.constraintlayout:constraintlayout-core",
    "org.jetbrains.kotlinx:kotlinx-coroutines-core-jvm",
    "org.jetbrains.kotlinx:kotlinx-coroutines-android",
    "org.jetbrains.kotlinx:kotlinx-serialization-core-jvm",
    // whole groups below (matched by group name) are supplied by Xamarin.AndroidX NuGet packages

)

val providedGroups = setOf(
    "androidx.lifecycle", "androidx.activity", "androidx.core", "androidx.annotation", "androidx.arch.core",
    "androidx.vectordrawable", "androidx.emoji2", "androidx.customview", "androidx.savedstate", "androidx.collection",
    "androidx.concurrent", "androidx.startup", "androidx.tracing", "androidx.profileinstaller", "androidx.fragment",
    "androidx.viewpager", "androidx.viewpager2", "androidx.transition", "androidx.recyclerview", "androidx.print",
    "androidx.localbroadcastmanager", "androidx.loader", "androidx.legacy", "androidx.interpolator",
    "androidx.dynamicanimation", "androidx.drawerlayout", "androidx.documentfile", "androidx.cursoradapter",
    "androidx.coordinatorlayout", "androidx.cardview", "androidx.versionedparcelable", "androidx.autofill",
    "androidx.browser", "androidx.resourceinspection", "com.google.code.gson", "com.google.errorprone", "com.google.guava",
    "androidx.slidingpanelayout", "androidx.swiperefreshlayout",
)

val sdkModule = "com.github.FiuuPayment:Mobile-XDK-Fiuu_Android_Library"

tasks.register("exportForMaui") {
    group = "maui"
    description = "Copies the Fiuu SDK and its runtime dependencies into the MAUI project."

    doLast {
        val config = configurations.getByName("releaseRuntimeClasspath")

        // The artifact views below are lenient (a pure-jar component has no "aar" variant and vice versa), which also
        // hides real failures. So check for them explicitly, BEFORE touching the previous export.
        val unresolved = config.incoming.resolutionResult.allDependencies
            .filterIsInstance<UnresolvedDependencyResult>()
        if (unresolved.isNotEmpty()) {
            throw GradleException(
                "Could not resolve required dependencies (is JitPack / the network reachable?):\n" +
                    unresolved.joinToString("\n") { "  - ${it.attempted.displayName}: ${it.failure.message}" } +
                    "\nThe previous export in $mauiLibsDir was left untouched."
            )
        }

        val aarView = config.incoming.artifactView {
            attributes { attribute(Attribute.of("artifactType", String::class.java), "aar") }
            lenient(true)
        }
        val jarView = config.incoming.artifactView {
            attributes { attribute(Attribute.of("artifactType", String::class.java), "jar") }
            lenient(true)
        }

        val artifactFailures = (aarView.artifacts.failures + jarView.artifacts.failures)
        if (artifactFailures.isNotEmpty()) {
            throw GradleException(
                "Could not download required artifacts:\n" +
                    artifactFailures.joinToString("\n") { "  - ${it.message}" } +
                    "\nThe previous export in $mauiLibsDir was left untouched."
            )
        }

        fun skip(id: ComponentIdentifier): Boolean {
            val mid = id as? ModuleComponentIdentifier ?: return false
            return providedByMaui.contains("${mid.group}:${mid.module}") || (providedGroups.contains(mid.group) && !mid.module.contains("compose"))
        }

        // Collect first. Prefer the AAR of a component; fall back to its plain jar (the aar view skips pure-jar components).
        val toCopy = linkedMapOf<String, Pair<File, String>>() // "group:module" -> (file, target file name)
        listOf(aarView to "aar", jarView to "jar").forEach { (view, ext) ->
            view.artifacts.artifacts.forEach { a ->
                val id = a.id.componentIdentifier
                if (id is ModuleComponentIdentifier && !skip(id)) {
                    toCopy.putIfAbsent("${id.group}:${id.module}", a.file to "${id.group}_${id.module}-${id.version}.$ext")
                }
            }
        }

        if (!toCopy.containsKey(sdkModule)) {
            throw GradleException(
                "The Fiuu SDK ($sdkModule:$fiuuXdkVersion) was not resolved, so nothing was exported. " +
                    "The previous export in $mauiLibsDir was left untouched."
            )
        }

        val sdkFile = toCopy.getValue(sdkModule).first
        val sdkHash = sdkFile.sha256()
        if (!sdkHash.equals(fiuuXdkSha256, ignoreCase = true)) {
            throw GradleException(
                "The Fiuu SDK AAR hash did not match the pinned SHA-256.\n" +
                    "  expected: $fiuuXdkSha256\n" +
                    "  actual:   $sdkHash\n" +
                    "The previous export in $mauiLibsDir was left untouched."
            )
        }

        val expectedHashes = readExpectedHashes(exportedLibsHashesFile)
        val actualNames = toCopy.values.map { it.second }.toSet()
        val missing = expectedHashes.keys - actualNames
        val unexpected = actualNames - expectedHashes.keys
        if (missing.isNotEmpty() || unexpected.isNotEmpty()) {
            throw GradleException(
                "Exported Android libraries did not match the pinned file list in $exportedLibsHashesFile.\n" +
                    (if (missing.isNotEmpty()) "  missing: ${missing.sorted().joinToString()}\n" else "") +
                    (if (unexpected.isNotEmpty()) "  unexpected: ${unexpected.sorted().joinToString()}\n" else "") +
                    "The previous export in $mauiLibsDir was left untouched."
            )
        }

        toCopy.values.forEach { (file, name) ->
            val actualHash = file.sha256()
            val expectedHash = expectedHashes.getValue(name)
            if (!actualHash.equals(expectedHash, ignoreCase = true)) {
                throw GradleException(
                    "SHA-256 mismatch for $name.\n" +
                        "  expected: $expectedHash\n" +
                        "  actual:   $actualHash\n" +
                        "The previous export in $mauiLibsDir was left untouched."
                )
            }
        }

        // Everything resolved: now replace the previous export.
        mauiLibsDir.mkdirs()
        mauiLibsDir.listFiles()?.forEach { it.delete() }
        toCopy.values.forEach { (file, name) -> file.copyTo(mauiLibsDir.resolve(name), overwrite = true) }
        mauiLibsDir.resolve("fiuu-sdk.version").writeText("$sdkModule:$fiuuXdkVersion")
        mauiLibsDir.resolve("fiuu-sdk.sha256").writeText(fiuuXdkSha256)
        println("Exported ${toCopy.size} libraries to $mauiLibsDir")
    }
}

fun readExpectedHashes(file: File): Map<String, String> {
    if (!file.isFile) {
        throw GradleException("Pinned Android library hashes are missing: $file")
    }

    val hashes = linkedMapOf<String, String>()
    file.readLines().forEachIndexed { index, raw ->
        val line = raw.trim()
        if (line.isEmpty() || line.startsWith("#"))
            return@forEachIndexed

        val parts = line.split(Regex("\\s+"), limit = 2)
        if (parts.size != 2 || parts[0].length != 64) {
            throw GradleException("Invalid hash line ${index + 1} in $file")
        }
        hashes[parts[1]] = parts[0].lowercase()
    }

    if (hashes.isEmpty()) {
        throw GradleException("Pinned Android library hashes are empty: $file")
    }
    return hashes
}

fun File.sha256(): String {
    val digest = MessageDigest.getInstance("SHA-256")
    inputStream().use { input ->
        val buffer = ByteArray(DEFAULT_BUFFER_SIZE)
        while (true) {
            val read = input.read(buffer)
            if (read <= 0) break
            digest.update(buffer, 0, read)
        }
    }
    return digest.digest().joinToString("") { "%02x".format(it) }
}
