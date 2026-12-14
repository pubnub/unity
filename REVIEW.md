# REVIEW.md

Review instructions for the PubNub Unity SDK. The review action provides the general procedure, the severity definitions, the finding format with examples
and the handling of earlier findings; this file only holds what is specific to this repository.

## Scope

- Apply `AGENTS.md`. Read `.cursor/rules/unity-threading.mdc` before reviewing `Runtime/`, `Samples~/`, `Assets/Example/` or `Assets/Snippets/`, and `.cursor/rules/pnconfig-asset.mdc` before reviewing `PNConfigAsset`, its inspector, `PubnubUnityUtils` or `.asset` files. Name the rule in each finding.
- When the PR imports a new `PubnubApiUnity.dll`, check it against `.claude/skills/update-csharp-sdk/SKILL.md`.
- Paths in these instructions are relative to the repository root, which is your working directory. The package is `PubNubUnity/Assets/PubNub`; paths below that start with `Runtime/`, `Editor/` or `Tests/` are inside it.
- You can't open the Unity Editor, build or run tests. CI only runs play-mode tests in the Unity 2021.3.8f1 editor, so it compiles the editor-time code but never makes a player, IL2CPP or WebGL build and never compiles `Samples~/`.
- Almost all SDK behavior lives in the C# SDK, imported as the precompiled `Runtime/Plugins/PubnubApiUnity.dll`. Review this repository's thin Unity layer: dispatching to the main thread, `PNConfigAsset`, `PNManagerBehaviour`, the WebGL transport, the logger, the JSON adapter and the extension methods.
- Trace changes from the public `PubnubApi.Unity` entry point (`PubnubUnityUtils.NewUnityPubnub()`, `PNManagerBehaviour`, `SubscribeCallbackListener`, the `Execute(Action<...>)` extensions) through the C# SDK call it wraps to the user callback.
- Search for callers in `Runtime/`, `Editor/`, `Tests/`, `Samples~/`, `PubNubUnity/Assets/Example/` and `PubNubUnity/Assets/Snippets/`.

## Writing findings

Write the way a helpful teammate would in a code review: plain words, say what you noticed and why it matters, then suggest a fix. Explain, don't just assert.

## Review checklist

### Main thread and async

Rule: `.cursor/rules/unity-threading.mdc`.

- C# SDK callbacks and listener events run on thread-pool threads. Code that calls user code or Unity APIs (GameObjects, components, UI, textures, most of `UnityEngine`) from them goes through the `Dispatcher`: `Dispatcher.Dispatch(...)`, `action.Dispatch(arg1, arg2)` or `Dispatcher.DispatchTask(task, callback)`. A Unity API called from a thread-pool thread throws, so a miss is `high`.
- `SubscribeCallbackListener` re-raises every `SubscribeCallback` event through the `Dispatcher`. Each event has an `on...` event, a constructor parameter and a dispatched handler, wired in both constructors.
- Code that resumes into user callbacks, such as the `ExecAsyncOperations` `Execute(Action<T, PNStatus>)` extensions, awaits **without** `ConfigureAwait(false)`, so a call started on the main thread resumes there. Adding `ConfigureAwait(false)` there moves user callbacks off the main thread; report it as `high`.
- Internal code that never touches Unity APIs or user code, such as `UnityWebGLHttpClientService`, awaits **with** `ConfigureAwait(false)`.
- New `Execute(Action<...>)` extensions follow the existing ones exactly: `var res = await op.ExecuteAsync(); callback?.Invoke(res.Result, res.Status);`.
- No `.Result`, `.Wait()` or `GetAwaiter().GetResult()`; on the main thread they freeze the game.
- Runtime code, `PNManagerBehaviour`, samples and customer-facing snippets create instances with `PubnubUnityUtils.NewUnityPubnub()` or `PNManagerBehaviour`, not `new Pubnub(...)`, so they get the Unity transport, JSON adapter and logger. Tests and snippets that demonstrate a raw or custom setup are exempt.

### PNConfigAsset

Rule: `.cursor/rules/pnconfig-asset.mdc`.

- A setting changes in three places together: the public field in `Runtime/Util/PNConfigAsset.cs` (defaulting to the C# default, except the `demo` keys), the mapping in `implicit operator PNConfiguration`, and the `propNames` list in `Editor/PNConfigAssetEditor.cs`, in field order. A missing mapping silently ignores the setting and a missing `propNames` entry hides it from the inspector; each miss is `major`.
- A renamed field has `[FormerlySerializedAs("OldName")]`; without it, existing assets lose the value. A removed field loses data in existing assets and is a breaking change.
- Fields use Unity-serializable types only (primitives, strings, enums). Complex values such as `RetryConfiguration`, `CryptoModule` or `Proxy` are built inside the operator from simple fields.
- An obsolete C# setting keeps its field, gets a `[Tooltip]` naming the replacement (as `LogVerbosity` has), and stays mapped while the C# property exists.
- Unity-only fields (`EnableWebGLBuildMode`, `LogToUnityConsole`) aren't mapped; `PubnubUnityUtils.NewUnityPubnub(PNConfigAsset, userId)` reads them. `UserId` stays `[NonSerialized]`.

### C# SDK imports

Rule: the `update-csharp-sdk` skill. Applies when `Runtime/Plugins/PubnubApiUnity.dll` changes.

- `PubnubApiUnity.dll` and `PubnubApiUnity.xml` change together. `THIRD-PARTY-NOTICES.txt` and `LICENSE-APACHE-2.0.txt` change when the C# SDK's dependencies changed.
- The DLL is the `netstandard2.0` Release build with BouncyCastle merged in, about 6 MB. Check its size with `git cat-file -s HEAD:PubNubUnity/Assets/PubNub/Runtime/Plugins/PubnubApiUnity.dll`. A DLL around 1 MB is unmerged or the `net6.0` build, which fails at runtime in Unity; report it as `high`.
- The DLL keeps its name (`Tests/Tests.asmdef` references it by file name), and `PubnubApiUnity.dll.meta` is unchanged, because it holds the plugin import settings.
- You can't diff the binary. Use the `PubnubApiUnity.xml` diff and the PR description to find what changed, then check the Unity-layer follow-ups:

  | C# change | Unity file to update |
  | --- | --- |
  | `PNConfiguration` setting (`P:PubnubApi.PNConfiguration.*` in the XML) | `Runtime/Util/PNConfigAsset.cs` and `propNames` in `Editor/PNConfigAssetEditor.cs` |
  | New `SubscribeCallback` / `SubscribeCallbackExt` event | `Runtime/Adapters/SubscribeCallbackListener.cs` |
  | `NewtonsoftJsonDotNet.cs` or `IJsonPluggableLibrary` | `Runtime/Util/NewtonsoftJsonUnity.cs` |
  | `IHttpClientService`, `TransportRequest` or `TransportResponse` | `Runtime/Util/UnityWebGLHttpClientService.cs` |
  | New operation or builder method | `Runtime/Adapters/ExecAsyncOperations.cs` and `SubscribeOperation.cs` extensions, where they fit |
  | `Pubnub` constructor, `SetLogger` or `SetJsonPluggableLibrary` | `Runtime/Util/PubnubUnityUtils.cs` |
  | New or changed docs snippet | `PubNubUnity/Assets/Snippets/` |

  A missing listener event or config field means Unity users never get the feature; report it as `major`. A missing convenience extension is `minor`.

### Unity layer code

- `NewtonsoftJsonUnity.cs` is a copy of the C# SDK's `NewtonsoftJsonDotNet.cs` and keeps its style and IL2CPP workarounds. Ported changes match the C# file, including the `IsValidJson` operation list.
- New code in `UnityWebGLHttpClientService` follows the C# `IHttpClientService` contract: transport failures go into `TransportResponse.Error` instead of being thrown, timeouts set `IsTimeOut`, and `transportRequest.Timeout` and its cancellation token are honored. The existing `ArgumentException`s for PUT and PATCH requests without a body are pre-existing.
- Runtime code doesn't use the `UnityEditor` namespace outside `#if UNITY_EDITOR`. Play-mode tests run in the editor, so CI passes while player builds fail.
- Unity APIs newer than 2021.3 are guarded with version defines, as `PubnubUnityUtils` does with `#if UNITY_6000_5_OR_NEWER`. CI compiles only with 2021.3.8f1, so code inside `#if UNITY_6000_5_OR_NEWER`, `#if UNITY_WEBGL` or other platform guards is never compiled; read it carefully against the APIs it calls.
- WebGL has no background threads. Report new `Thread`, `System.Timers.Timer` or `Task.Run` usage in code that runs in WebGL builds.
- Under IL2CPP, report `dynamic`, `Reflection.Emit`, `Expression.Compile()` and other runtime code generation.
- Package code uses at most C# 9 syntax.
- Behavior that belongs in the C# SDK (REST calls, request building, crypto, the event engine) is fixed there, not reimplemented or patched around in the Unity layer.

### Public API and breaking changes

Games use the public `PubnubApi.Unity` types, the extension methods and the `PNConfigAsset` fields.

- Breaking changes may be intentional, but must be declared in the PR description. Check:
  - removal, renaming or retyping of a public type, member, extension method or `PNConfigAsset` field
  - changed constructor or method parameters, including the order of `SubscribeCallbackListener`'s constructor parameters, which other packages (the Unity Chat SDK) call
  - removed `[Obsolete]` overloads, which must keep working
  - behavior breaks: callbacks no longer delivered on the main thread, changed defaults, or a changed `NewUnityPubnub()` transport selection
- Report one `high` finding for all undeclared breaks. Anchor it to the most significant one, name the others, and prefer a compatibility-preserving `[Obsolete]` overload.

### .meta files and assemblies

- Every new file or folder under `PubNubUnity/Assets/` has a `.meta` in the same PR. Unity ignores package assets without one when the package is installed from git, so a miss under `PubNubUnity/Assets/PubNub/` is `major`; elsewhere it is `minor`.
- Existing `.meta` files are never deleted or regenerated; a changed `guid:` breaks every reference to the asset. A deleted asset has its `.meta` deleted too.
- The assemblies keep their names and references: runtime `Runtime/PubNubAPI.asmdef`, editor-only `Editor/PubNubAPIEditor.asmdef` (references the runtime by GUID), and tests `Tests/Tests.asmdef` (references the DLL by file name).

### Security

- No real keys or tokens in the diff, including assets, scenes, snippets, samples and tests. The committed config assets (`PubNubUnity/Assets/PNConfigAsset.asset`, `PubNubUnity/Assets/PubNub/Samples/DemoKeys.asset`, `PubNubUnity/Assets/PubNub/Samples~/PubNubManagerSample/PNSampleConfigAsset.asset`) contain only empty or `demo` keys. A real key is `critical`.
- New `Debug.Log` calls and `UnityPubNubLogger` changes never print keys, tokens or cipher keys.
- No new package dependencies beyond `com.unity.nuget.newtonsoft-json` without a stated reason.

### Build and release integrity

CI does not catch these.

- The release bot owns versions and the changelog. A hand edit is `minor`: `"version"` in `package.json`, `VERSION`, `version` and `changelog` in `.pubnub.yml`, the `README.md` download link and `Runtime/Util/UnityPNSDKSource.cs`.
- `Samples~/` is never compiled. Check sample code by reading it against the current API: every type, method and parameter it uses exists. The `samples` paths in `package.json` match real folders.
- No changes to `Library/`, `Temp/`, `Logs/`, `UserSettings/` or `ProjectSettings/` unless the PR says why; Unity rewrites them and local changes are usually noise.

### Tests

- New Unity-layer behavior comes with a play-mode test in `Tests/` that would fail without it, as `AesGcmCryptoModule.cs` covers an earlier import. A miss is `major`.
- Tests read keys from the `PUB_KEY`, `SUB_KEY` and `PAM_SECRET_KEY` environment variables (as `PNTestBase` does), never from literals.
- Tests that wait for callbacks assert that the callback ran and fail on timeout, instead of passing when nothing arrives.

### Snippets

`PubNubUnity/Assets/Snippets/` mirrors the C# SDK's `src/PubnubApi.Snippets/` for the Unity docs, and CI compiles it.

- Preserve `// snippet.<name>` and `// snippet.end` markers and names.
- Use `"demo"` or placeholder keys and show the Unity patterns customers should copy: `PubnubUnityUtils.NewUnityPubnub()`, `SubscribeCallbackListener` for anything that touches Unity objects, and the `Execute(Action<...>)` extensions.
- Wording and punctuation problems in shipped comments are `nitpick`.

## Do not report

- Formatting and style: tabs and `class X {` braces are the Unity-layer style; `NewtonsoftJsonUnity.cs` keeps the C# SDK's style.
- Taste and vague suggestions: naming preferences, new abstractions, and performance concerns without a concrete hot path.
- The existing behaviors listed under "Known quirks" in `AGENTS.md`: events stalling while `Time.timeScale == 0`, the `LogLevel` default of `All`, the settings `PNConfigAsset` doesn't expose, the missing null check in `PNManagerBehaviour` teardown, and the old CI files. Do report new code that copies them or makes them worse.
- The established `async void` `Execute(Action<...>)` extensions and their awaits without `ConfigureAwait(false)`.
- Problems inside the C# SDK itself; they belong in the `pubnub/c-sharp` repository.
- Compile errors and play-mode test failures that the required `Tests` workflow reports. Do report what it doesn't cover: player, IL2CPP and WebGL builds, guarded code, and `Samples~/`.
- Generated and out-of-scope paths: the contents of `PubnubApiUnity.dll` and `PubnubApiUnity.xml` beyond the import checks above, `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, generated `*.csproj` and `*.sln` files, `PubNubUnity/Assets/TextMesh Pro/`, `AppVeyorScripts/`, `TravisScripts/`, `_appveyor.yml`, `.github/.release/` and lockfiles.
