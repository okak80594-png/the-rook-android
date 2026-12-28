#!/usr/bin/env bash
set -uo pipefail
PROJECT=/project/ExportedProject
BUILD_METHOD="${BUILD_METHOD:-Colon5Build.PerformBuild}"

echo "=== LICENSE FILES"
ls -la /root/.local/share/unity3d/Unity/ 2>/dev/null || true
find /root/.config/unity3d /root/.cache/unity3d -maxdepth 3 -type f 2>/dev/null | head -n 30 || true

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

echo "=== OUTPUT"
ls -la "$PROJECT/build/Android" 2>/dev/null || echo "no build output"
exit $RC
