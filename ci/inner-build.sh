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

LICENSE_OK=0

# Unity 2020.3 ships Licensing Client 1.12.1, which lacks --include-personal.
# Only use the client route when it supports personal seats.
if [ -x "$LC" ] && "$LC" --help 2>&1 | grep -q -- '--include-personal'; then
  echo "=== ACTIVATE LC (--activate-all --include-personal)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    "$LC" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | tee "$ACT"
    if grep -qE 'Activation processed successfully|Serial number assigned to|ASSIGN_SEAT' "$ACT" \
       && ! grep -qE 'No seat available|No license activation found|No valid license|Activation failed' "$ACT"; then
      LICENSE_OK=1
      break
    fi
    echo "=== LC activation attempt $i failed/not usable"
    sleep 10
  done
else
  echo "=== Licensing Client lacks --include-personal; using Unity editor personal activation route"
fi

# GameCI's working route for 2020.3 personal seats: launch the editor GUI under
# Xvfb from an empty directory, WITHOUT -batchmode/-nographics. It logs in,
# acquires a Personal seat ("Serial number assigned to") and quits.
if [ "$LICENSE_OK" != 1 ]; then
  ACT_DIR=/tmp/colon5-activate
  mkdir -p "$ACT_DIR"
  echo "=== EDITOR ACTIVATION (personal seat)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    ( cd "$ACT_DIR" && xvfb-run -a -s "-screen 0 1280x1024x24" unity-editor -logFile /dev/stdout -quit \
        -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" ) 2>&1 | tee "$ACT"
    ARC=${PIPESTATUS[0]}
    echo "=== editor activation attempt $i exit $ARC"
    ls -la /root/.local/share/unity3d/Unity/ 2>/dev/null || true
    if grep -q "Serial number assigned to" "$ACT"; then
      LICENSE_OK=1
      break
    fi
    if [ "$i" -lt 3 ]; then sleep 15; fi
  done
fi
echo "=== LICENSE GRANTED: $LICENSE_OK ulf=$([ -s "$ULF" ] && echo yes || echo no)"

echo "=== BUILD ($BUILD_METHOD)"
# COLON FIVE exported project references an invalid default cursor texture; use Unity default.
sed -i -E 's/^  defaultCursor: .*/  defaultCursor: {fileID: 0}/' "$PROJECT/ProjectSettings/ProjectSettings.asset"
grep -n 'defaultCursor' "$PROJECT/ProjectSettings/ProjectSettings.asset" || true

RC=1
for attempt in 1 2 3 4 5; do
  BLOG=$(mktemp)
  xvfb-run -a -s "-screen 0 1280x1024x24" unity-editor -nographics -quit -batchmode -accept-apiupdate -logFile /dev/stdout \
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
