# Unity work with Claude Code

## Run the tests

The creator usually has this project open in Unity, and Unity allows one editor per project. Never run batch mode on `game/` itself or close their editor. Test an isolated copy. On APFS, `cp -c` makes it quickly and keeps the import cache. Run this from the repository root, in the background:

```sh
U=/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity
P=PlayMode   # or EditMode
D="$OUT/run-$P"; rm -rf "$D"; mkdir -p "$D/docs"
cp -cR game "$D/" && cp -cR docs/examples "$D/docs/" && rm -rf "$D/game/Temp"
"$U" -batchmode -projectPath "$D/game" -runTests -testPlatform $P -testResults "$OUT/$P.xml" -logFile "$OUT/$P.log"
```

- `OUT` is a temporary folder outside the repository. Give each suite its own copy to run both at once.
- Don't add `-quit`, which can end the run before the tests do. Read the counts from the XML. No XML usually means a compile error, so search the log for `error CS`.
- Add `-testFilter Zuppi.Exploration.Tests.BridgeMissionTests` to run one class.
- Tests must set `ForestJournal.Folder` to a temporary folder. Never point them at a real save.

## Change the scene

`EnchantedForest.unity` may have unsaved changes in the open editor. Make scene changes in a copy, test there, then copy back only the files you changed. Tell the creator to reload the scene when Unity asks.

`BuildFont`, `BuildForest`, `BuildMission`, `BuildSounds`, `BuildSettings` and `BuildGuide` in `Assets/Zuppi/Editor/` regenerate parts of the scene. Change the builder, not the objects it makes, or the next rebuild will discard the edit.

## Build for the phone

Build in a copy with `-buildTarget Android -executeMethod AndroidBuild.Run`. The APK lands in that copy's `game/Builds/Zuppi-dev.apk`. The reference phone is the Galaxy S25 FE and the package is `com.zuppi.prototype`.

Unity cannot read the installed Android command-line tools 24.0 and stops with "Platform Tools version 0.0". Without changing the creator's SDK or preferences, make a temporary folder that links to everything in `~/Library/Android/sdk`, with a copy of `cmdline-tools/21.0` as `cmdline-tools/latest`. Pass it for that one build as `ANDROID_HOME` and `ANDROID_SDK_ROOT`, and pass `~/Library/Android/sdk/ndk/27.2.12479018` as `ANDROID_NDK_ROOT`. A valid SDK path in Unity's own preferences wins over these variables, which stopped a build on 26 December 2026. Check the `Android SDK:` line in the log. If it shows `~/Library/Android/sdk`, ask the creator to choose `~/Library/Android/unity-sdk`, a linked folder that already uses the 21.0 tools, under **Settings, External Tools**. Unity restarts adb while building, so check that `adb devices` lists the phone again before installing.

Install only when the creator wants it. The phone holds a real adventure, so before each install:

1. Check with `adb shell dumpsys window | grep mCurrentFocus` that nobody is playing.
2. Pull `/sdcard/Android/data/com.zuppi.prototype/files/Saves` to a new folder outside the repository and compare checksums.
3. Use `adb install -r`, which keeps the save. Never uninstall or clear app data to get past an error.
4. Compare the save again after installing.

Report Editor results and phone results separately.
