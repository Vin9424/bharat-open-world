#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="/home/antigravity/BharatOpenWorld_Android"
BUILD_DIR="$PROJECT_DIR/build"
SDK="/opt/android-sdk"
BT="$SDK/build-tools/34.0.0"
PLATFORM="$SDK/platforms/android-34/android.jar"
OUT_APK="$BUILD_DIR/BharatOpenWorld_Native.apk"

rm -rf "$BUILD_DIR"
mkdir -p "$BUILD_DIR"/{gen,obj,dex,res_compiled}

echo "[1/6] Compiling Android resources with aapt2..."
"$BT/aapt2" compile --dir "$PROJECT_DIR/res" -o "$BUILD_DIR/res_compiled/resources.zip"

echo "[2/6] Linking APK skeleton & generating R.java..."
"$BT/aapt2" link \
  -I "$PLATFORM" \
  --manifest "$PROJECT_DIR/AndroidManifest.xml" \
  -o "$BUILD_DIR/app-unsigned-unaligned.apk" \
  --java "$BUILD_DIR/gen" \
  "$BUILD_DIR/res_compiled/resources.zip" \
  --auto-add-overlay

echo "[3/6] Compiling Java sources (target JDK 8 bytecode for universal Android compatibility)..."
javac --release 8 -cp "$PLATFORM" -d "$BUILD_DIR/obj" \
  "$BUILD_DIR/gen/com/bharatstudio/openworld/R.java" \
  "$PROJECT_DIR/src/com/bharatstudio/openworld/"*.java

echo "[4/6] Converting JVM classes to Dalvik DEX with d8..."
"$BT/d8" --lib "$PLATFORM" --min-api 24 --output "$BUILD_DIR/dex" \
  $(find "$BUILD_DIR/obj" -name '*.class')

echo "[5/6] Packaging classes.dex & zipaligning..."
cp "$BUILD_DIR/app-unsigned-unaligned.apk" "$BUILD_DIR/app-with-dex.apk"
(cd "$BUILD_DIR/dex" && zip -q -u "$BUILD_DIR/app-with-dex.apk" classes.dex)
"$BT/zipalign" -f -p 4 "$BUILD_DIR/app-with-dex.apk" "$BUILD_DIR/app-aligned.apk"

echo "[6/6] Signing APK with debug keystore & verifying signature..."
KEYSTORE="$BUILD_DIR/debug.keystore"
keytool -genkeypair -v -keystore "$KEYSTORE" -storepass android -alias androiddebugkey \
  -keypass android -keyalg RSA -keysize 2048 -validity 10000 \
  -dname "CN=BharatOpenWorld,O=Studio,C=IN" >/dev/null 2>&1

"$BT/apksigner" sign \
  --ks "$KEYSTORE" --ks-pass pass:android --key-pass pass:android \
  --out "$OUT_APK" "$BUILD_DIR/app-aligned.apk"

"$BT/apksigner" verify --verbose "$OUT_APK"
ls -lh "$OUT_APK"
echo "APK READY: $OUT_APK"
