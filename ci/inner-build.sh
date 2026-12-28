#!/usr/bin/env bash
set -uo pipefail
PROJECT=/project/ExportedProject
BUILD_METHOD="${BUILD_METHOD:-Colon5Build.PerformBuild}"
LC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
ULF=/root/.local/share/unity3d/Unity/Unity_lic.ulf

if ! command -v xvfb-run >/dev/null 2>&1; then
  echo "=== INSTALL XVFB"
  apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y -qq xvfb xauth || true
fi

LC_OK=0
if [ -x "$LC" ]; then
  if "$LC" --help 2>&1 | grep -q -- '--include-personal'; then
    FLAGS="--activate-all --include-personal"
  else
    FLAGS="--activate-all"
  fi
  echo "=== ACTIVATE LC ($FLAGS)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    "$LC" $FLAGS --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | tee "$ACT"
    if grep -qE 'Activation processed successfully|Serial number assigned to|ASSIGN_SEAT' "$ACT" \
       && ! grep -qE 'No seat available|No license activation found|No valid license|Activation failed' "$ACT"; then
      LC_OK=1
      break
    fi
    echo "=== LC activation attempt $i failed/not usable"
    sleep 10
  done
else
  echo "=== Licensing Client not present"
fi

BUILD_CREDS=()
if [ "$LC_OK" != 1 ]; then
  echo "=== LEGACY ACTIVATION (unity-editor -username/-password)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    xvfb-run -a -s "-screen 0 1280x1024x24" unity-editor -nographics -quit -batchmode -logFile "$ACT" \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD"
    ARC=$?
    echo "=== legacy activation attempt $i exit $ARC"
    tail -80 "$ACT" || true
    ls -la /root/.local/share/unity3d/Unity/ 2>/dev/null || true
    if [ -s "$ULF" ] || grep -qE 'Successfully activated|License activated|License is valid|Next license update check' "$ACT"; then
      LC_OK=1
      break
    fi
    sleep 15
  done
fi
BUILD_CREDS=(-username "$UNITY_EMAIL" -password "$UNITY_PASSWORD")
echo "=== LICENSE READY: $LC_OK ulf=$([ -s "$ULF" ] && echo yes || echo no)"

echo "=== BUILD ($BUILD_METHOD)"
# COLON FIVE exported project references an invalid default cursor texture; use Unity default.
sed -i -E 's/^  defaultCursor: .*/  defaultCursor: {fileID: 0}/' "$PROJECT/ProjectSettings/ProjectSettings.asset"
grep -n 'defaultCursor' "$PROJECT/ProjectSettings/ProjectSettings.asset" || true

RC=1
for attempt in 1 2 3 4 5; do
  BLOG=$(mktemp)
  xvfb-run -a -s "-screen 0 1280x1024x24" unity-editor -nographics -quit -batchmode -accept-apiupdate -logFile /dev/stdout \
    "${BUILD_CREDS[@]}" \
    -projectPath "$PROJECT" -buildTarget Android -executeMethod "$BUILD_METHOD" 2>&1 | tee "$BLOG"
  RC=${PIPESTATUS[0]}
  echo "=== BUILD ATTEMPT $attempt EXIT $RC"
  if [ "$RC" -eq 0 ]; then break; fi
  if grep -qE 'status code 429|Too Many Requests|Could not GET|Could not resolve all files|Connect timed out|Read timed out|Could not download|No space left on device' "$BLOG"; then
    echo "=== MAVEN RATE LIMIT/NETWORK ERROR, retry $attempt in 30s"
    sleep 30
    continue
  fi
  break
done
echo "=== BUILD EXIT $RC"

echo "=== RETURN LICENSE"
RET=$(mktemp)
if [ -x "$LC" ]; then
  "$LC" --return-ulf 2>&1 | tee "$RET" || true
fi
if [ ! -s "$RET" ] || grep -q 'Ulf license file not found' "$RET"; then
  unity-editor -nographics -quit -batchmode -logFile /dev/stdout -returnlicense \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -projectPath "$PROJECT" 2>&1 | tail -30 || true
fi
echo "=== OUTPUT"
ls -la "$PROJECT/build/Android" 2>/dev/null || echo "no build output"
exit $RC
