#!/usr/bin/env bash
set -uo pipefail
PROJECT=/project/ExportedProject
BUILD_METHOD="${BUILD_METHOD:-Colon5Build.PerformBuild}"
LC=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
ULF=/root/.local/share/unity3d/Unity/Unity_lic.ulf

LICENSE_OK=0

# Unity 2020.3 ships Licensing Client 1.12.1, which lacks --include-personal.
if [ -x "$LC" ] && "$LC" --help 2>&1 | grep -q -- '--include-personal'; then
  echo "=== ACTIVATE LC (--activate-all --include-personal)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    "$LC" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | tee "$ACT"
    if grep -qE 'Serial number assigned to|ASSIGN_SEAT' "$ACT" \
       && ! grep -qE 'No seat available|No license activation found|No valid license|Activation failed' "$ACT"; then
      LICENSE_OK=1
      break
    fi
    if grep -qE 'Successfully updated UnityEntitlementLicense.xml' "$ACT"; then LICENSE_OK=1; break; fi
    echo "=== LC activation attempt $i failed/not usable"
    sleep 10
  done
else
  echo "=== Licensing Client lacks --include-personal; priming entitlements then editor personal activation route"
  if [ -x "$LC" ]; then
    "$LC" --activate-all --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | head -n 40 || true
  fi

  # Exact GameCI diagnostic PROBE 3 command (unity-editor wrapper already adds
  # xvfb-run and -batchmode): 2020.3 personal seat grant appears in the log as
  # 'Serial number assigned to: "<id>-UnityPersXXXX"'.
  echo "=== EDITOR ACTIVATION (personal seat, -batchmode -nographics)"
  for i in 1 2 3; do
    ACT=$(mktemp)
    unity-editor -logFile /dev/stdout -batchmode -nographics -quit \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" 2>&1 | tee "$ACT"
    ARC=${PIPESTATUS[0]}
    echo "=== editor activation attempt $i exit $ARC"
    if grep -q "Serial number assigned to" "$ACT"; then
      LICENSE_OK=1
      break
    fi
    if [ "$i" -lt 3 ]; then sleep 15; fi
  done

  echo "=== ENTITLEMENTS AFTER ATTEMPTS"
  if [ -x "$LC" ]; then
    "$LC" --showEntitlements --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | head -n 80 || true
  fi
fi
echo "=== LICENSE GRANTED: $LICENSE_OK ulf=$([ -s "$ULF" ] && echo yes || echo no)  ent=$([ -s /root/.local/share/unity3d/Unity/UnityEntitlementLicense.xml ] && echo yes || echo no)"
ls -la /root/.local/share/unity3d/Unity/ 2>/dev/null || true

echo "=== BUILD ($BUILD_METHOD)"
# COLON FIVE exported project references an invalid default cursor texture; use Unity default.
sed -i -E 's/^  defaultCursor: .*/  defaultCursor: {fileID: 0}/' "$PROJECT/ProjectSettings/ProjectSettings.asset"
grep -n 'defaultCursor' "$PROJECT/ProjectSettings/ProjectSettings.asset" || true

RC=1
for attempt in 1 2 3 4 5; do
  BLOG=$(mktemp)
  unity-editor -nographics -quit -accept-apiupdate -logFile /dev/stdout \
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
if [ -x "$LC" ]; then
  "$LC" --return-ulf 2>&1 | head -n 20 || true
fi
echo "=== OUTPUT"
ls -la "$PROJECT/build/Android" 2>/dev/null || echo "no build output"
exit $RC
