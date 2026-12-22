$ErrorActionPreference='Stop'
$b='D:\games\BSManager\BSInstances\1.40.8'
$p="$b\Plugins"
$m="$b\Beat Saber_Data\Managed"
$refs=foreach($name in "UnityEngine.TextRenderingModule","UnityEngine.ImageConversionModule","UnityEngine.TextCoreFontEngineModule","Unity.TextMeshPro","UnityEngine.AudioModule","mscorlib","netstandard","System","System.Core","IPA.Loader","Zenject","HMUI","Main","HMLib","VRUI","BeatmapCore","Core","GameplayCore","UnityEngine.CoreModule","UnityEngine.UI","UnityEngine.UIModule","UnityEngine.XRModule","UnityEngine.VRModule","UnityEngine.InputLegacyModule","UnityEngine.JSONSerializeModule","Newtonsoft.Json"){"/reference:$m\$name.dll"}
dotnet "$env:ProgramFiles\dotnet\sdk\8.0.302\Roslyn\bincore\csc.dll" /nologo /nostdlib /target:library /optimize+ /out:VRRecorder.dll /resource:manifest.json,VRRecorder.manifest.json /resource:Menu.bsml,VRRecorder.Menu.bsml "/reference:$p\BSML.dll" "/reference:$p\ReeCamera.dll" @refs /resource:tag1.png,VRRecorder.tag1.png /resource:tag2.png,VRRecorder.tag2.png /resource:tag3.png,VRRecorder.tag3.png /resource:tag4.png,VRRecorder.tag4.png /resource:tag5.png,VRRecorder.tag5.png /resource:tag6.png,VRRecorder.tag6.png /resource:controls.png,VRRecorder.controls.png Glyph.cs Song.cs Tablet.cs Grab.cs SelfCheck.cs Panel.cs Plugin.cs Markers.cs Editor.cs Path.cs
if($LASTEXITCODE){throw "compile failed"}
