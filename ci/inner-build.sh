#!/usr/bin/env bash
set -uo pipefail
PROJECT=/project/ExportedProject
BUILD_METHOD="${BUILD_METHOD:-Colon5Build.PerformBuild}"
LC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client

if ! command -v xvfb-run >/dev/null 2>&1; then
  echo "=== INSTALL XVFB"
  apt-get update -qq && DEBIAN_FRONTEND=noninteractive apt-get install -y -qq xvfb xauth || true
fi

ACTIVATE_OK=0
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
    if grep -qE 'Activation processed successfully|Serial number assigned to|ASSIGN_SEAT|License activated successfully|Personal license' "$ACT"; then
      ACTIVATE_OK=1
      break
    fi
    echo "=== LC activation attempt $i retry"
    sleep 15
  done
else
  echo "=== Licensing Client not present"
fi

if [ "$ACTIVATE_OK" != 1 ]; then
  echo "=== LEGACY ACTIVATION (unity-editor -username/-password)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    xvfb-run -a -s "-screen 0 1280x1024x24" unity-editor -nographics -quit -batchmode -logFile "$ACT" \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD"
    ARC=$?
    echo "=== legacy activation exit $ARC"
    tail -60 "$ACT" || true
    if [ "$ARC" -eq 0 ] || grep -qE 'Successfully activated|License activated|License is valid|NEXT LICENSE|LICENSE SYSTEM|Entitlement' "$ACT"; then
      ACTIVATE_OK=1
      break
    fi
    sleep 15
  done
fi
echo "=== ACTIVATION STATUS: $ACTIVATE_OK"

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
