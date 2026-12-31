param(
    [string]$AssemblyPath = "$PSScriptRoot\..\side\bin\Release\net10.0-windows10.0.26100.1\side.dll",
    [string]$MasaoModulePath = "",
    [switch]$WebView
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)
$global = $assembly.GetType('MasaoPlus.Global')
$cpd = $global.GetField('cpd').GetValue($null)
$projectType = $assembly.GetType('MasaoPlus.Project')
$control = $assembly.GetType('MasaoPlus.MasaoSpacePostControl')
$makeJson = $control.GetMethod('MakePostJson', [Reflection.BindingFlags]'Static,NonPublic')

foreach ($test in @(
    @{ File = 'sample.spj'; Package = 'CanvasMasao_v28.js'; Version = '2.8' },
    @{ File = 'game16.spj'; Package = 'CanvasMasao.js'; Version = 'fx16' },
    @{ File = 'game16.spj'; Package = 'MasaoKani2.js'; Version = 'kani2' },
    @{ File = 'game16.spj'; Package = 'CanvasMasao.js'; Version = 'fx16'; Advanced = $true }
)) {
    $project = $projectType::ParseXML((Resolve-Path (Join-Path $PSScriptRoot "..\projects\sample\$($test.File)")))
    $cpd.project = $project
    $cpd.runtime = $project.Runtime
    $cpd.runtime.Definitions.Package = $test.Package
    if ($test.Advanced) {
        $projectType::ConvertAllStageTo3rdMapData($project)
        $project.Use3rdMapData = $true
    }
    $project.Config.StageStart = 2
    $json = $makeJson.Invoke($null, @())
    $game = $json | ConvertFrom-Json
    if ($game.version -cne $test.Version -or $game.'masao-json-format-version' -cne 'draft-4' -or
        $null -eq $game.params -or $project.Config.StageStart -ne 2) {
        throw "Incorrect JSON or project mutation for $($test.Package)."
    }
    if ($test.Advanced -and $game.'advanced-map'.stages.Count -lt 1) { throw 'Advanced map was not exported.' }
    if ($json -cne $makeJson.Invoke($null, @())) { throw 'Repeated export changed the project or output.' }
    if ($MasaoModulePath) {
        $json | node -e 'const m=require(process.argv[1]);let s="";process.stdin.setEncoding("utf8");process.stdin.on("data",c=>s+=c);process.stdin.on("end",()=>{const g=m.format.load(JSON.parse(s));const unknown=Object.keys(g.params).filter(k=>!(k in m.param.data));if(unknown.length) throw Error("Unknown parameters: "+unknown.join(", "));});' $MasaoModulePath
        if ($LASTEXITCODE -ne 0) { throw "masao.space format validation failed for $($test.Package)." }
    }
}

$compatibility = $assembly.GetType('MasaoPlus.MasaoSpaceCompatibility')
$prepareGame = $compatibility.GetMethod('Prepare', [Reflection.BindingFlags]'Static,NonPublic')
$optionIndex = -1
for ($i = 0; $i -lt $project.Config.Configurations.Length; $i++) {
    if ($project.Config.Configurations[$i].Name -eq "'bc-use-rounddown'") { $optionIndex = $i; break }
}
if ($optionIndex -lt 0) { throw 'The test project must contain the rounddown option.' }
$originalOption = $project.Config.Configurations[$optionIndex]
$originalCulture = [Globalization.CultureInfo]::CurrentUICulture
try {
    [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo('ja-JP')
    $option = $originalOption
    $option.Value = 'false'
    $project.Config.Configurations[$optionIndex] = $option
    $baseline = $prepareGame.Invoke($null, @($project, $makeJson.Invoke($null, @())))
    if ($baseline.Item2.Count -ne 0) { throw 'A compatible project must not produce compatibility warnings.' }
    $defaultFont = 'Helvetica,Arial,ＭＳ ゴシック,HG ゴシックB Sun,HG ゴシックB,monospace'
    $testGame = @{
        'masao-json-format-version' = 'draft-4'
        version = 'fx16'
        params = @{
            font_score = $defaultFont
            mcs_screen_size = '2'
            boss_destroy = '1'
            message_back_red = '0'
            view_move_type = '2'
        }
    }
    $inputJson = [string]($testGame | ConvertTo-Json -Depth 20 -Compress)
    $prepared = $prepareGame.Invoke($null, @($project, $inputJson))
    $clean = $prepared.Item1 | ConvertFrom-Json
    if ($prepared.Item2.Count -ne 0 -or $null -ne $clean.params.font_score -or
        $null -ne $clean.params.mcs_screen_size -or $clean.params.view_move_type -cne '2') {
        throw 'Default unsupported parameters must not cause warnings or be sent to the site.'
    }

    $testGame.params.font_score = 'serif'
    $testGame.params.mcs_screen_size = '1'
    $testGame.params.boss_destroy = '2'
    $testGame.params.message_back_red = '123'
    $testGame.params.view_move_type = '3'
    $inputJson = [string]($testGame | ConvertTo-Json -Depth 20 -Compress)
    $prepared = $prepareGame.Invoke($null, @($project, $inputJson))
    $clean = $prepared.Item1 | ConvertFrom-Json
    foreach ($key in @('font_score', 'mcs_screen_size', 'boss_destroy', 'message_back_red', 'view_move_type')) {
        if (@($prepared.Item2 | Where-Object { $_ -match [regex]::Escape($key) }).Count -ne 1) {
            throw "The changed setting $key must be identified exactly once."
        }
    }
    if ($prepared.Item2.Count -ne 5 -or $null -ne $clean.params.font_score -or
        $null -ne $clean.params.mcs_screen_size -or $null -ne $clean.params.boss_destroy -or
        $null -ne $clean.params.message_back_red -or $clean.params.view_move_type -cne '3' -or
        $testGame.params.font_score -cne 'serif') {
        throw 'Preparing unsupported settings must preserve supported values and the original project data.'
    }
    $option.Value = 'true'
    $project.Config.Configurations[$optionIndex] = $option
    $prepared = $prepareGame.Invoke($null, @($project, $inputJson))
    if (@($prepared.Item2 | Where-Object { $_ -match 'bc-use-rounddown' }).Count -ne 1) {
        throw 'The enabled rounddown option must be reported.'
    }
    $testGame.version = '2.8'
    $prepared = $prepareGame.Invoke($null, @($project, [string]($testGame | ConvertTo-Json -Depth 20 -Compress)))
    if (@($prepared.Item2 | Where-Object { $_ -match 'bc-use-rounddown' }).Count -ne 0) {
        throw 'The FX-only rounddown option must not be reported for 2.8.'
    }

    $option.Value = 'false'
    $project.Config.Configurations[$optionIndex] = $option
    $originalConfigurations = $project.Config.Configurations.Clone()
    try {
        $changes = @{
            font_score = 'serif'
            mcs_screen_size = '1'
            boss_destroy = '2'
            'message_back_@' = '123,0,0'
            view_move_type = '3'
            ximage1_x = '17'
        }
        for ($i = 0; $i -lt $project.Config.Configurations.Length; $i++) {
            $setting = $project.Config.Configurations[$i]
            if ($changes.ContainsKey($setting.Name)) {
                $setting.Value = $changes[$setting.Name]
                $project.Config.Configurations[$i] = $setting
            }
        }
        $projectJson = $makeJson.Invoke($null, @())
        $prepared = $prepareGame.Invoke($null, @($project, $projectJson))
        foreach ($key in @('font_score', 'mcs_screen_size', 'boss_destroy', 'message_back_red', 'view_move_type', 'ximage1_x')) {
            if (@($prepared.Item2 | Where-Object { $_ -match [regex]::Escape($key) }).Count -ne 1) {
                throw "A real project change to $key must be reported."
            }
        }
        if ($MasaoModulePath) {
            $prepared.Item1 | node -e 'const m=require(process.argv[1]);let s="";process.stdin.setEncoding("utf8");process.stdin.on("data",c=>s+=c);process.stdin.on("end",()=>{const g=m.format.load(JSON.parse(s));const unknown=Object.keys(g.params).filter(k=>!(k in m.param.data));if(unknown.length) throw Error("Unknown parameters: "+unknown.join(", "));});' $MasaoModulePath
            if ($LASTEXITCODE -ne 0) { throw 'The prepared project contains parameters rejected by masao.space.' }
            $localSystem = $global.GetField('config').GetValue($null).localSystem
            $initialOutput = $localSystem.OutPutInititalSourceCode
            try {
                $localSystem.OutPutInititalSourceCode = $true
                $preparedAll = $prepareGame.Invoke($null, @($project, $makeJson.Invoke($null, @())))
                if ($preparedAll.Item2.Count -ne 6) { throw 'Default values must not produce extra compatibility warnings.' }
                $preparedAll.Item1 | node -e 'const m=require(process.argv[1]);let s="";process.stdin.setEncoding("utf8");process.stdin.on("data",c=>s+=c);process.stdin.on("end",()=>{const g=m.format.load(JSON.parse(s));const unknown=Object.keys(g.params).filter(k=>!(k in m.param.data));if(unknown.length) throw Error("Unknown parameters: "+unknown.join(", "));});' $MasaoModulePath
                if ($LASTEXITCODE -ne 0) { throw 'Initial-value output contains parameters rejected by masao.space.' }
            }
            finally { $localSystem.OutPutInititalSourceCode = $initialOutput }
        }
        foreach ($setting in $project.Config.Configurations) {
            if ($changes.ContainsKey($setting.Name) -and $setting.Value -cne $changes[$setting.Name]) {
                throw "Preparing a game modified the project setting $($setting.Name)."
            }
        }
    }
    finally { $project.Config.Configurations = $originalConfigurations }

    $testGame.version = 'fx16'
    $testGame.params = @{}
    $testGame['advanced-map'] = @{
        stages = @(
            @{ layers = @(
                @{ type = 'mapchip'; src = 'custom-layer.png'; map = @() },
                @{ type = 'main'; map = @() },
                @{ type = 'mapchip'; map = @() }
            ) },
            @{ layers = @(@{ type = 'main'; map = @() }, @{ type = 'mapchip'; map = @() }) }
        )
    }
    $prepared = $prepareGame.Invoke($null, @($project, [string]($testGame | ConvertTo-Json -Depth 20 -Compress)))
    if ($prepared.Item2.Count -ne 3 -or
        @($prepared.Item2 | Where-Object { $_ -match 'ステージ1' }).Count -ne 3 -or
        @($prepared.Item2 | Where-Object { $_ -match '背景レイヤー1' }).Count -ne 2 -or
        @($prepared.Item2 | Where-Object { $_ -match 'custom-layer\.png' }).Count -ne 1) {
        throw 'Multiple layers, their order, and custom images must be reported with stage and layer locations.'
    }
    $clean = $prepared.Item1 | ConvertFrom-Json
    if ($clean.'advanced-map'.stages[0].layers.Count -ne 3) { throw 'The original map layers must be preserved in the posted data.' }
}
finally {
    $project.Config.Configurations[$optionIndex] = $originalOption
    [Globalization.CultureInfo]::CurrentUICulture = $originalCulture
}

$cpd.runtime.Definitions.Package = 'unknown.js'
try {
    $null = $makeJson.Invoke($null, @())
    throw 'Unsupported runtimes must be rejected.'
}
catch {
    $exception = $_.Exception
    while ($null -ne $exception -and $exception -isnot [InvalidOperationException]) { $exception = $exception.InnerException }
    if ($null -eq $exception) { throw }
}
if ($project.Config.StageStart -ne 2) { throw 'A failed export modified the starting stage.' }

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
public sealed class MasaoSpaceFakeHandler : HttpMessageHandler
{
    public readonly List<string> Paths = new();
    public readonly List<string> Bodies = new();
    public readonly List<string> Tokens = new();
    public string FailPath;
    public string HttpFailPath;
    public string ResponsePath;
    public string ResponseBody;
    public string MyDataBody;
    public string GameBody;
    public bool LogoutChangesSession;
    public string InitialHtml = "<script type=\"text/plain\" id=\"initial-data\" data-data=\"{&quot;csrfToken&quot;:&quot;csrf-verify&quot;,&quot;session&quot;:{&quot;loggedin&quot;:false}}\"></script>";
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        string path = request.RequestUri.AbsolutePath;
        Paths.Add(path);
        Bodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(token));
        Tokens.Add(request.Headers.TryGetValues("X-CSRF-Token", out var values) ? string.Join("", values) : "");
        if (path == "/api/user/logout" && LogoutChangesSession)
            InitialHtml = InitialHtml.Replace("loggedin&quot;:true", "loggedin&quot;:false");
        string body = path == ResponsePath ? ResponseBody
            : path == "/api/user/mydata" && MyDataBody != null ? MyDataBody
            : path == "/api/game/get" && GameBody != null ? GameBody
            : path == "/" ? InitialHtml
            : path == FailPath ? "{\"error\":\"test failure\"}"
            : path == "/api/user/mydata" ? "{\"data\":{}}"
            : path == "/api/user/login" ? "{\"user\":\"fake-user\"}"
            : path == "/api/user/logout" ? "{\"error\":null,\"user\":null}"
            : path == "/api/file/upload" ? "{\"id\":\"file123\"}"
            : "{\"id\":42}";
        return new HttpResponseMessage(path == HttpFailPath ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)
            { Content = new StringContent(body) };
    }
}
public sealed class MasaoSpaceTestVerifier
{
    public int Calls;
    public bool Fail;
    public TaskCompletionSource<bool> Pending;
    public int LogoutCalls;
    public bool LogoutFail;
    public Task Logout()
    {
        LogoutCalls++;
        return LogoutFail ? Task.FromException(new InvalidOperationException("test logout failure")) : Task.CompletedTask;
    }
    public Task Verify(string user, string password)
    {
        Calls++;
        if (Fail) return Task.FromException(new InvalidOperationException("test verification failure"));
        return Pending == null ? Task.CompletedTask : Pending.Task;
    }
}
public sealed class MasaoSpaceTestPostFlow
{
    public readonly TaskCompletionSource<bool> Login = new();
    public int PostCount;
    public Task<bool> EnsureLogin() => Login.Task;
    public Task Post() { PostCount++; return Task.CompletedTask; }
}
public sealed class MasaoSpaceSessionTest
{
    public bool Temporary;
    public bool FailSync;
    public int Synchronizations;
    public int Logouts;
    public TaskCompletionSource<bool> Pending = new();
    public void Synchronize()
    {
        Synchronizations++;
        if (FailSync) throw new InvalidOperationException("test cookie sync failure");
    }
    public Task Operation() => Pending.Task;
    public bool IsTemporary() => Temporary;
    public Task Logout() { Logouts++; return Task.CompletedTask; }
}
public sealed class MasaoSpaceCallbacks
{
    public int Uploaded;
    public bool Uploading;
    public bool Submitting;
    public void OnUploading() => Uploading = true;
    public void OnUpload(int value) => Uploaded = value;
    public void OnSubmit() => Submitting = true;
}
public sealed class MasaoSpaceExceptionObserver : IDisposable
{
    public Exception Last;
    public MasaoSpaceExceptionObserver() { AppDomain.CurrentDomain.FirstChanceException += Observe; }
    private void Observe(object sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs args)
    {
        if (args.Exception.StackTrace?.Contains("HTMLInheritance.OK_Click") == true) Last = args.Exception;
    }
    public void Dispose() { AppDomain.CurrentDomain.FirstChanceException -= Observe; }
}
'@
$apiType = $assembly.GetType('MasaoPlus.MasaoSpaceApi')
$resourceType = $assembly.GetType('MasaoPlus.MasaoSpaceResource')
$dialogType = $assembly.GetType('MasaoPlus.MasaoSpacePostDialog')
$usageMethod = $dialogType.GetMethod('ResourceUsage', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($test in @(@('filename_pattern', 'pattern'), @('filename_fx_bgm_stage1', 'bgm'), @('filename_se_dengeki', 'se'), @('filename_second_haikei4', 'haikei'))) {
    if ($usageMethod.Invoke($null, @($test[0])) -cne $test[1]) { throw "Incorrect resource usage: $($test[0])" }
}
if ($null -ne $usageMethod.Invoke($null, @('filename_oriboss_left1'))) { throw 'Unsupported resources must not be sent.' }
$sessionTest = [MasaoSpaceSessionTest]::new()
$sessionHandler = [MasaoSpaceFakeHandler]::new()
$sessionClient = [Net.Http.HttpClient]::new($sessionHandler)
$sessionClient.BaseAddress = [Uri]'https://masao.space/'
$originalContext = [Threading.SynchronizationContext]::Current
$sessionControl = [Activator]::CreateInstance($control, $true)
[Threading.SynchronizationContext]::SetSynchronizationContext($null)
try {
    $sessionApi = [Activator]::CreateInstance($apiType, [Reflection.BindingFlags]'Instance,NonPublic,Public', $null, @($sessionClient, 'csrf-test'), $null)
    $authenticate = $control.GetMethod('AuthenticateAsync', [Reflection.BindingFlags]'Instance,NonPublic')
    $isTemporary = $control.GetProperty('TemporarySession', [Reflection.BindingFlags]'Instance,NonPublic')
    $synchronize = [Action]$sessionTest.Synchronize
    $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $true, $synchronize)).GetAwaiter().GetResult()
    if ($isTemporary.GetValue($sessionControl)) { throw 'A remembered login must stay signed in after the operation.' }
    $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $false, $synchronize)).GetAwaiter().GetResult()
    if (!$isTemporary.GetValue($sessionControl)) { throw 'An unremembered login must be marked for logout.' }
    $sessionHandler.FailPath = '/api/user/login'
    try {
        $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $true, $synchronize)).GetAwaiter().GetResult()
        throw 'A failed account switch must fail.'
    }
    catch { if ($_.Exception.ToString() -notmatch 'test failure') { throw } }
    finally { $sessionHandler.FailPath = $null }
    if (!$isTemporary.GetValue($sessionControl)) { throw 'A failed account switch must still log out the temporary account.' }
    $sessionTest.FailSync = $true
    try {
        $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $true, $synchronize)).GetAwaiter().GetResult()
        throw 'A failed cookie synchronization must fail.'
    }
    catch { if ($_.Exception.ToString() -notmatch 'test cookie sync failure') { throw } }
    finally { $sessionTest.FailSync = $false }
    if (!$isTemporary.GetValue($sessionControl)) { throw 'A failed account switch must preserve temporary cleanup.' }
    $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $true, $synchronize)).GetAwaiter().GetResult()
    if ($isTemporary.GetValue($sessionControl)) { throw 'Switching to a remembered account must retain its session.' }
    $sessionTest.FailSync = $true
    try {
        $null = $authenticate.Invoke($sessionControl, @($sessionApi, 'user', 'password', $false, $synchronize)).GetAwaiter().GetResult()
        throw 'A failed temporary cookie synchronization must fail.'
    }
    catch { if ($_.Exception.ToString() -notmatch 'test cookie sync failure') { throw } }
    if (!$isTemporary.GetValue($sessionControl)) { throw 'A partially synchronized temporary login must be cleaned up.' }
}
finally {
    $sessionControl.Dispose()
    $sessionClient.Dispose()
    [Threading.SynchronizationContext]::SetSynchronizationContext($originalContext)
}

$hostType = $assembly.GetType('MasaoPlus.MasaoSpacePostHost')
$runWithCleanup = $hostType.GetMethod('RunWithSessionCleanupAsync', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($temporary in @($true, $false)) {
    $flow = [MasaoSpaceSessionTest]::new()
    $flow.Temporary = !$temporary
    $operation = [Func[Threading.Tasks.Task]]$flow.Operation
    $isTemporary = [Func[bool]]$flow.IsTemporary
    $logout = [Func[Threading.Tasks.Task]]$flow.Logout
    $running = $runWithCleanup.Invoke($null, @($operation, $isTemporary, $logout))
    if ($running.IsCompleted -or $flow.Logouts -ne 0) { throw 'The operation must finish before automatic logout.' }
    $flow.Temporary = $temporary
    $flow.Pending.SetResult($true)
    $null = $running.GetAwaiter().GetResult()
    if ($flow.Logouts -ne [int]$temporary) { throw 'Cleanup must follow the latest remembered-account choice.' }
}
$flow = [MasaoSpaceSessionTest]::new()
$flow.Temporary = $true
$flow.Pending.SetException([InvalidOperationException]::new('test operation failure'))
try {
    $running = $runWithCleanup.Invoke($null, @([Func[Threading.Tasks.Task]]$flow.Operation, [Func[bool]]$flow.IsTemporary, [Func[Threading.Tasks.Task]]$flow.Logout))
    $null = $running.GetAwaiter().GetResult()
    throw 'The failed operation must be reported.'
}
catch { if ($_.Exception.ToString() -notmatch 'test operation failure') { throw } }
if ($flow.Logouts -ne 1) { throw 'Temporary accounts must also be logged out after a failed operation.' }

$handler = [MasaoSpaceFakeHandler]::new()
$client = [Net.Http.HttpClient]::new($handler)
$client.BaseAddress = [Uri]'https://masao.space/'
$api = [Activator]::CreateInstance($apiType, [Reflection.BindingFlags]'Instance,NonPublic,Public', $null, @($client, 'csrf-test'), $null)
$checkLogin = $apiType.GetMethod('CheckLoginAsync', [Reflection.BindingFlags]'Instance,NonPublic')
$loginApi = $apiType.GetMethod('LoginAsync', [Reflection.BindingFlags]'Instance,NonPublic')
$logoutApi = $apiType.GetMethod('LogoutAsync', [Reflection.BindingFlags]'Instance,NonPublic')
$postGame = $apiType.GetMethod('PostAsync', [Reflection.BindingFlags]'Instance,NonPublic')
$getGame = $apiType.GetMethod('GetGameAsync', [Reflection.BindingFlags]'Instance,NonPublic')
$resources = [Array]::CreateInstance($resourceType, 2)
$file = (Resolve-Path "$PSScriptRoot\..\projects\sample\pattern.gif").Path
$resources.SetValue([Activator]::CreateInstance($resourceType, @('filename_pattern', 'pattern', $file)), 0)
$resources.SetValue([Activator]::CreateInstance($resourceType, @('filename_title', 'pattern', $file)), 1)
$anonymousHtml = $handler.InitialHtml
try {
    $handler.InitialHtml = $anonymousHtml.Replace('loggedin&quot;:false', 'loggedin&quot;:true')
    $handler.LogoutChangesSession = $true
    $null = $logoutApi.Invoke($api, @()).GetAwaiter().GetResult()
    if ($handler.Paths[$handler.Paths.Count - 2] -cne '/api/user/logout' -or
        $handler.Bodies[$handler.Bodies.Count - 2] -cne '_csrf=csrf-test' -or
        $handler.Paths[$handler.Paths.Count - 1] -cne '/' -or $handler.InitialHtml -cne $anonymousHtml) {
        throw 'Logout must use the current session and CSRF token.'
    }
    $handler.LogoutChangesSession = $false
    $handler.InitialHtml = $anonymousHtml.Replace('loggedin&quot;:false', 'loggedin&quot;:true')
    try {
        $null = $logoutApi.Invoke($api, @()).GetAwaiter().GetResult()
        throw 'A response that remains signed in must not count as a successful logout.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'InvalidOperationException') { throw }
    }
}
finally {
    $handler.InitialHtml = $anonymousHtml
    $handler.Paths.Clear()
    $handler.Bodies.Clear()
    $handler.Tokens.Clear()
}
$callbacks = [MasaoSpaceCallbacks]::new()
$onUploading = [Action]$callbacks.OnUploading
$onUpload = [Action[int]]$callbacks.OnUpload
$onSubmit = [Action]$callbacks.OnSubmit
try {
    $null = $checkLogin.Invoke($api, @()).GetAwaiter().GetResult()
    $result = $postGame.Invoke($api, @('{"params":{}}', 'test title', 'description', [string[]]@('tag1', 'tag2'), $true, $resources, $onUploading, $onUpload, $onSubmit)).GetAwaiter().GetResult()
    if ($result -ne 42 -or $callbacks.Uploaded -ne 1 -or !$callbacks.Uploading -or !$callbacks.Submitting) { throw 'Posting result or deduplicated upload is incorrect.' }
    if (($handler.Paths -join ',') -cne '/api/user/mydata,/api/file/upload,/api/game/new') { throw 'Unexpected API request sequence.' }
    if ($handler.Tokens[1] -cne 'csrf-test' -or $handler.Bodies[1] -notmatch 'name="?usage"?' -or $handler.Bodies[1] -notmatch 'pattern') { throw 'Multipart upload is missing CSRF or resource usage.' }
    $fields = @{}
    foreach ($pair in $handler.Bodies[2].Split('&')) {
        $parts = $pair.Split('=', 2)
        $fields[[Net.WebUtility]::UrlDecode($parts[0])] = [Net.WebUtility]::UrlDecode($parts[1])
    }
    $metadata = $fields.metadata | ConvertFrom-Json
    $mapped = $fields.resources | ConvertFrom-Json
    if ($fields._csrf -cne 'csrf-test' -or $fields.game -cne '{"params":{}}' -or
        $metadata.title -cne 'test title' -or !$metadata.hidden -or $metadata.tags.Count -ne 2 -or
        $mapped.Count -ne 2 -or $mapped[0].id -cne 'file123' -or $mapped[1].target -cne 'filename_title') {
        throw 'Posting request did not preserve the game, metadata, or uploaded resource IDs.'
    }
    $null = $loginApi.Invoke($api, @('example-user', 'example-password')).GetAwaiter().GetResult()
    $loginFields = @{}
    foreach ($pair in $handler.Bodies[3].Split('&')) {
        $parts = $pair.Split('=', 2)
        $loginFields[[Net.WebUtility]::UrlDecode($parts[0])] = [Net.WebUtility]::UrlDecode($parts[1])
    }
    if ($handler.Paths[3] -cne '/api/user/login' -or $loginFields._csrf -cne 'csrf-test' -or
        $loginFields.user -cne 'example-user' -or $loginFields.password -cne 'example-password') {
        throw 'Login request did not preserve the required fields.'
    }
    $handler.FailPath = '/api/file/upload'
    $callbacks.Uploaded = 0
    $callbacks.Uploading = $false
    $callbacks.Submitting = $false
    try {
        $null = $postGame.Invoke($api, @('{}', 'test', '', [string[]]@(), $true, $resources, $onUploading, $onUpload, $onSubmit)).GetAwaiter().GetResult()
        throw 'Upload errors must be reported.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'test failure') { throw }
    }
    if ($callbacks.Uploaded -ne 0 -or !$callbacks.Uploading -or $callbacks.Submitting) { throw 'A failed upload must not submit the game.' }
    $handler.FailPath = '/api/game/new'
    $callbacks.Uploading = $false
    $callbacks.Uploaded = 0
    $callbacks.Submitting = $false
    try {
        $null = $postGame.Invoke($api, @('{}', 'test', '', [string[]]@(), $true, $resources, $onUploading, $onUpload, $onSubmit)).GetAwaiter().GetResult()
        throw 'Game submission errors must be reported.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'test failure') { throw }
    }
    if (!$callbacks.Submitting -or $callbacks.Uploaded -ne 1) { throw 'Submission errors must preserve upload progress and submission state.' }
    $handler.FailPath = '/api/user/mydata'
    try {
        $null = $checkLogin.Invoke($api, @()).GetAwaiter().GetResult()
        throw 'Login errors must be reported.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'test failure') { throw }
    }
    $handler.FailPath = '/api/user/login'
    try {
        $null = $loginApi.Invoke($api, @('example-user', 'example-password')).GetAwaiter().GetResult()
        throw 'Login failures must be reported.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'test failure') { throw }
    }
    $handler.ResponsePath = '/api/user/login'
    $handler.ResponseBody = '{"error":"ユーザー名またはパスワードが間違っています。"}'
    $cultureBeforeLoginTest = [Globalization.CultureInfo]::CurrentUICulture
    try {
        foreach ($test in @(
            @{ Culture = 'ja-JP'; Message = 'ユーザー名またはパスワードが間違っています。' },
            @{ Culture = 'en-US'; Message = 'The user ID or password is incorrect.' }
        )) {
            [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo($test.Culture)
            try {
                $null = $loginApi.Invoke($api, @('example-user', 'example-password')).GetAwaiter().GetResult()
                throw 'Invalid credentials must be rejected.'
            }
            catch {
                if ($_.Exception.ToString() -notlike "*$($test.Message)*") { throw }
            }
        }
    }
    finally { [Globalization.CultureInfo]::CurrentUICulture = $cultureBeforeLoginTest }
    $handler.ResponsePath = '/api/game/get'
    $handler.ResponseBody = '{"game":{"version":"fx","params":{"time_max":"321"},"resources":[{"target":"filename_pattern","id":"fixture.png"}],"script":"testScript();","advanced-map":{"stages":[]}},"metadata":{"title":"fixture"}}'
    $gameResponse = $getGame.Invoke($api, @(42)).GetAwaiter().GetResult()
    if ($handler.Paths[$handler.Paths.Count - 1] -cne '/api/game/get' -or
        $handler.Bodies[$handler.Bodies.Count - 1] -cne '_csrf=csrf-test&id=42') {
        throw 'Game retrieval must send the game ID and session CSRF token.'
    }
    $importType = $assembly.GetType('MasaoPlus.MasaoSpaceImport')
    $createImport = $importType.GetMethod('CreateAsync', [Reflection.BindingFlags]'Static,NonPublic')
    $imported = $createImport.Invoke($null, @($client, $gameResponse)).GetAwaiter().GetResult()
    $assetDirectory = $importType.GetProperty('AssetDirectory', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($imported)
    try {
        $importJson = $importType.GetProperty('Json', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($imported) | ConvertFrom-Json
        if ($importJson.version -cne 'fx16' -or $importJson.'masao-json-format-version' -cne 'draft-4' -or
            $importJson.params.time_max -cne '321' -or $importJson.params.filename_pattern -cne 'fixture.png' -or
            $importJson.metadata.title -cne 'fixture' -or $importJson.script -cne 'testScript();' -or
            $null -eq $importJson.'advanced-map' -or
            $importType.GetProperty('Title', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($imported) -cne 'fixture' -or
            !$importType.GetProperty('HasScript', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($imported) -or
            !(Test-Path -LiteralPath (Join-Path $assetDirectory 'fixture.png'))) {
            throw 'Fetched game data and assets must be prepared for project conversion.'
        }
    }
    finally { $imported.Dispose() }
    $getProjectName = $assembly.GetType('MasaoPlus.MasaoSpaceImportWorkflow').GetMethod(
        'GetProjectName', [Reflection.BindingFlags]'Static,NonPublic')
    if ($getProjectName.Invoke($null, @('ステージ名', 42)) -cne 'ステージ名' -or
        $getProjectName.Invoke($null, @('ステージ:名. ', 42)) -cne 'ステージ_名' -or
        $getProjectName.Invoke($null, @(' . ', 42)) -cne 'masao-42') {
        throw 'Imported project names must use the game title and fall back safely when it cannot be used as a file name.'
    }
    if (Test-Path -LiteralPath $assetDirectory) { throw 'Downloaded temporary assets must be cleaned up.' }
    $gameResponse['game']['resources'][0]['id'] = [System.Text.Json.Nodes.JsonValue]::Create('../fixture.png')
    try {
        $null = $createImport.Invoke($null, @($client, $gameResponse)).GetAwaiter().GetResult()
        throw 'Resource paths must not escape the temporary directory.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch '素材|resource') { throw }
    }
    $handler.ResponseBody = '{"error":"そのゲームは非公開です。"}'
    try {
        $null = $getGame.Invoke($api, @(42)).GetAwaiter().GetResult()
        throw 'Private game errors must be distinguishable from other failures.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'MasaoSpacePrivateGameException') { throw }
    }
    $handler.HttpFailPath = '/api/game/get'
    try {
        $null = $getGame.Invoke($api, @(42)).GetAwaiter().GetResult()
        throw 'HTTP failures must not produce a game.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'HTTP 503') { throw }
    }
    $handler.HttpFailPath = $null
    $badResponse = [System.Text.Json.Nodes.JsonNode]::Parse('{"game":{},"metadata":{}}')
    try {
        $null = $createImport.Invoke($null, @($client, $badResponse)).GetAwaiter().GetResult()
        throw 'Invalid game data must not produce an import.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'InvalidOperationException') { throw }
    }
}
finally { $client.Dispose() }

$getOwnedGame = $apiType.GetMethod('GetOwnedGameAsync', [Reflection.BindingFlags]'Instance,NonPublic')
foreach ($scenario in @(
    @{ Name = 'own-public'; User = '{"data":{"id":"owner-1"}}'; Game = '{"game":{},"metadata":{"owner":"owner-1","hidden":false}}'; Success = $true },
    @{ Name = 'own-private'; User = '{"data":{"id":"owner-1"}}'; Game = '{"game":{},"metadata":{"owner":"owner-1","hidden":true}}'; Success = $true },
    @{ Name = 'other-public'; User = '{"data":{"id":"owner-1"}}'; Game = '{"game":{},"metadata":{"owner":"owner-2","hidden":false}}'; Success = $false },
    @{ Name = 'different-case'; User = '{"data":{"id":"owner-1"}}'; Game = '{"game":{},"metadata":{"owner":"OWNER-1"}}'; Success = $false },
    @{ Name = 'missing-user'; User = '{"data":{}}'; Game = '{"game":{},"metadata":{"owner":"owner-1"}}'; Success = $false },
    @{ Name = 'missing-owner'; User = '{"data":{"id":"owner-1"}}'; Game = '{"game":{},"metadata":{}}'; Success = $false },
    @{ Name = 'logged-out'; User = '{"error":"not logged in"}'; Game = '{"game":{},"metadata":{"owner":"owner-1"}}'; Success = $false },
    @{ Name = 'other-private'; User = '{"data":{"id":"owner-1"}}'; Game = '{"error":"そのゲームは非公開です。"}'; Success = $false }
)) {
    $handler = [MasaoSpaceFakeHandler]::new()
    $handler.MyDataBody = $scenario.User
    $handler.GameBody = $scenario.Game
    $client = [Net.Http.HttpClient]::new($handler)
    $client.BaseAddress = [Uri]'https://masao.space/'
    try {
        $api = [Activator]::CreateInstance($apiType, [Reflection.BindingFlags]'Instance,NonPublic,Public', $null, @($client, 'csrf-test'), $null)
        $success = $false
        try {
            $null = $getOwnedGame.Invoke($api, @(42)).GetAwaiter().GetResult()
            $success = $true
        }
        catch {
            if ($scenario.Success) { throw }
            if ($scenario.Name -eq 'other-public' -and $_.Exception.ToString() -notmatch 'MasaoSpace_ImportNotOwned|投稿した作品のみ|games posted by') { throw }
        }
        if ($success -ne $scenario.Success) { throw "Incorrect ownership decision: $($scenario.Name)." }
        $expectedPaths = if ($scenario.Name -in @('missing-user', 'logged-out')) { '/api/user/mydata' } else { '/api/user/mydata,/api/game/get' }
        if (($handler.Paths -join ',') -cne $expectedPaths) { throw "Unexpected ownership check requests: $($scenario.Name)." }
    }
    finally { $client.Dispose() }
}

$handler = [MasaoSpaceFakeHandler]::new()
$handler.MyDataBody = '{"data":{"id":"owner-1"}}'
$handler.ResponsePath = '/api/game/find'
$entries = @(1..50 | ForEach-Object { @{ id = $_; owner = 'owner-1'; title = "Game $_"; hidden = ($_ -eq 1) } })
$handler.ResponseBody = @{ metadatas = $entries } | ConvertTo-Json -Depth 4 -Compress
$client = [Net.Http.HttpClient]::new($handler)
$client.BaseAddress = [Uri]'https://masao.space/'
try {
    $api = [Activator]::CreateInstance($apiType, [Reflection.BindingFlags]'Instance,NonPublic,Public', $null, @($client, 'csrf-test'), $null)
    $getMyGames = $apiType.GetMethod('GetMyGamesAsync', [Reflection.BindingFlags]'Instance,NonPublic')
    $gamesPage = $getMyGames.Invoke($api, @(50)).GetAwaiter().GetResult()
    if ($gamesPage.Count -ne 50 -or $gamesPage[0].Id -ne 1 -or !$gamesPage[0].Hidden -or
        $handler.Bodies[$handler.Bodies.Count - 1] -cne '_csrf=csrf-test&owner=owner-1&skip=50&limit=50') {
        throw 'The list must request the signed-in user and include public and private games with pagination.'
    }
    $handler.ResponseBody = '{"metadatas":[{"id":42,"owner":"owner-2","title":"Other","hidden":false}]}'
    try {
        $null = $getMyGames.Invoke($api, @(0)).GetAwaiter().GetResult()
        throw 'Games belonging to another user must not appear in the selection.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'InvalidOperationException') { throw }
    }
    $handler.ResponseBody = '{"metadatas":[]}'
    if ($getMyGames.Invoke($api, @(0)).GetAwaiter().GetResult().Count -ne 0) { throw 'An empty game list must be supported.' }
    $handler.MyDataBody = '{"error":"not logged in"}'
    try {
        $null = $getMyGames.Invoke($api, @(0)).GetAwaiter().GetResult()
        throw 'Listing games must require a signed-in user.'
    }
    catch {
        if ($_.Exception.ToString() -notmatch 'not logged in') { throw }
    }
    $handler.MyDataBody = '{"data":{"id":"owner-1"}}'
    $handler.ResponseBody = @{ metadatas = $entries } | ConvertTo-Json -Depth 4 -Compress
    $listType = $assembly.GetType('MasaoPlus.MasaoSpaceGameListDialog')
    $list = [Activator]::CreateInstance($listType, [Reflection.BindingFlags]'Instance,NonPublic', $null, @($api), $null)
    try {
        $list.ShowInTaskbar = $false
        $list.StartPosition = [Windows.Forms.FormStartPosition]::Manual
        $list.Location = [Drawing.Point]::new(-30000, -30000)
        $list.Show()
        [Windows.Forms.Application]::DoEvents()
        $flags = [Reflection.BindingFlags]'Instance,NonPublic'
        $gameList = $listType.GetField('games', $flags).GetValue($list)
        $nextPage = $listType.GetField('next', $flags).GetValue($list)
        $previousPage = $listType.GetField('previous', $flags).GetValue($list)
        if ($gameList.Items.Count -ne 50 -or !$nextPage.Enabled -or $previousPage.Enabled) {
            throw 'The first page of the game selector must list games and enable next page.'
        }
        $handler.ResponseBody = '{"metadatas":[]}'
        $nextPage.PerformClick()
        [Windows.Forms.Application]::DoEvents()
        if ($gameList.Items.Count -ne 0 -or $nextPage.Enabled -or !$previousPage.Enabled -or
            $handler.Bodies[$handler.Bodies.Count - 1] -notmatch 'skip=50') {
            throw 'The game selector must navigate to an empty next page and allow returning.'
        }
        $handler.ResponseBody = @{ metadatas = $entries } | ConvertTo-Json -Depth 4 -Compress
        $previousPage.PerformClick()
        [Windows.Forms.Application]::DoEvents()
        if ($gameList.Items.Count -ne 50 -or $previousPage.Enabled) { throw 'The game selector must return to the first page.' }
        $gameList.Items[0].Selected = $true
        $listType.GetMethod('ChooseGame', $flags).Invoke($list, @())
        if ($listType.GetProperty('GameId', $flags).GetValue($list) -ne 1) { throw 'The selected game must be passed to import.' }
    }
    finally { $list.Dispose() }
}
finally { $client.Dispose() }

$runtimeMatch = $assembly.GetType('MasaoPlus.Dialogs.HTMLInheritance').GetMethod('MatchesImportedRuntime', [Reflection.BindingFlags]'Static,NonPublic')
if (!$runtimeMatch.Invoke($null, @('fx16', 'CanvasMasao.js')) -or
    !$runtimeMatch.Invoke($null, @('2.8', 'CanvasMasao_v28.js')) -or
    $runtimeMatch.Invoke($null, @('2.8', 'CanvasMasao.js'))) {
    throw 'Imported games must select a matching runtime.'
}

# Exercise runtime discovery rather than injecting the combo-box entries used by the project-creation tests below.
$discoveryType = $assembly.GetType('MasaoPlus.Dialogs.HTMLInheritance')
$discoveryRuntimeType = $assembly.GetType('MasaoPlus.Runtime')
$supportsImport = $discoveryType.GetMethod('SupportsImportedRuntime', [Reflection.BindingFlags]'Static,NonPublic')
$bundledRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\runtime')).Path
$bundledFile = Join-Path $bundledRoot '01普通の正男.xml'
$bundledDir = Join-Path $bundledRoot '01普通の正男'
$bundledRuntime = $discoveryRuntimeType::ParseXML($bundledFile)
if (!$supportsImport.Invoke($null, @('kani2', $bundledRuntime, [string]$bundledDir)) -or
    !$supportsImport.Invoke($null, @('fx16', $bundledRuntime, [string]$bundledDir)) -or
    $supportsImport.Invoke($null, @('2.8', $bundledRuntime, [string]$bundledDir)) -or
    $supportsImport.Invoke($null, @('kani2', $bundledRuntime, [string]$bundledRoot)) -or
    $supportsImport.Invoke($null, @('unknown', $bundledRuntime, [string]$bundledDir))) {
    throw 'Runtime compatibility must account for the bundled Kani2 extension.'
}
$originalHeader = $bundledRuntime.DefaultConfigurations.HeaderHTML
try {
    $bundledRuntime.DefaultConfigurations.HeaderHTML = '<script src="CanvasMasao.js"></script>'
    if ($supportsImport.Invoke($null, @('kani2', $bundledRuntime, [string]$bundledDir))) {
        throw 'A runtime that does not load the Kani2 extension must not be offered for Kani2.'
    }
}
finally { $bundledRuntime.DefaultConfigurations.HeaderHTML = $originalHeader }

$definition = $global.GetField('definition').GetValue($null)
$originalRuntimeDir = $definition.RuntimeDir
try {
    $definition.RuntimeDir = $bundledRoot
    $discoveryFlags = [Reflection.BindingFlags]'Instance,Public,NonPublic'
    $discoveryConstructor = $discoveryType.GetConstructor([Reflection.BindingFlags]'Instance,NonPublic', $null,
        [Type[]]@([string], [string], [string], [string], [string]), $null)
    foreach ($discoveryVersion in @('kani2', 'fx16', '2.8')) {
        $discoveryDialog = $discoveryConstructor.Invoke([object[]]@(
            'https://masao.space/play/2184', '{}', [string]$discoveryVersion, [string]$bundledDir, 'fixture'))
        try {
            $discoveryType.GetMethod('Inheritance_Shown', $discoveryFlags).Invoke($discoveryDialog, @($null, [EventArgs]::Empty))
            $discoverySet = $discoveryType.GetField('RuntimeSet', $discoveryFlags).GetValue($discoveryDialog)
            $discoveryFiles = $discoveryType.GetField('runtimes', $discoveryFlags).GetValue($discoveryDialog)
            $expectedFile = if ($discoveryVersion -eq '2.8') { '05まさおコンストラクション Version 2.81.xml' } else { '01普通の正男.xml' }
            if ($discoverySet.SelectedIndex -lt 0 -or $discoverySet.Items.Count -ne $discoveryFiles.Count -or
                @($discoveryFiles | Where-Object { [IO.Path]::GetFileName($_) -eq $expectedFile }).Count -ne 1) {
                throw "Runtime discovery failed for $discoveryVersion."
            }
        }
        finally { $discoveryDialog.Dispose() }
    }
}
finally { $definition.RuntimeDir = $originalRuntimeDir }

$inheritanceType = $assembly.GetType('MasaoPlus.Dialogs.HTMLInheritance')
$runtimeType = $assembly.GetType('MasaoPlus.Runtime')
$integrationRoot = [IO.Directory]::CreateTempSubdirectory('SideImportTest-').FullName
$lastProjectDirectory = $global.GetField('config').GetValue($null).lastData.ProjDir
try {
    $cases = @(@{ Name = 'standard' }, @{ Name = 'advanced' }, @{ Name = 'kani2' })
    foreach ($testCase in $cases) {
        $case = $testCase.Name
        $version = if ($case -eq 'kani2') { 'kani2' } else { 'fx16' }
        $runtimeName = '01普通の正男.xml'
        $runtimeFile = (Resolve-Path (Join-Path $PSScriptRoot "..\runtime\$runtimeName")).Path
        $runtimeData = $runtimeType::ParseXML($runtimeFile)
        $assetDirectory = Join-Path $integrationRoot 'assets'
        [IO.Directory]::CreateDirectory($assetDirectory) | Out-Null
        [IO.File]::Copy((Join-Path (Split-Path -Parent $runtimeFile) '01普通の正男\pattern.gif'), (Join-Path $assetDirectory 'fixture.gif'), $true)
        $fixture = @{
            'masao-json-format-version' = 'draft-4'; version = $version
            params = @{ time_max = '321'; filename_pattern = 'fixture.gif' }
            metadata = @{ title = 'Import fixture' }
            resources = @(@{ target = 'filename_pattern'; id = 'fixture.gif' })
        }
        if ($case -in @('standard', 'kani2')) { $fixture.params['map0-0'] = '12' }
        elseif ($case -eq 'advanced') {
            $fixture['advanced-map'] = @{
                stages = @(@{
                    size = @{ x = 180; y = 30 }
                    layers = @(
                        @{ type = 'main'; src = ''; map = ,@(12, 13) },
                        @{ type = 'mapchip'; src = ''; map = ,@(2) }
                    )
                })
            }
        }
        $json = [string]($fixture | ConvertTo-Json -Depth 20 -Compress)
        $constructor = $inheritanceType.GetConstructor([Reflection.BindingFlags]'Instance,NonPublic', $null,
            [Type[]]@([string], [string], [string], [string], [string]), $null)
        $dialog = $constructor.Invoke([object[]]@(
            'https://masao.space/play/42', [string]$json, [string]$version, [string]$assetDirectory, [string]$case))
        try {
            $flags = [Reflection.BindingFlags]'Instance,Public,NonPublic'
            $inheritanceType.GetField('runtimes', $flags).GetValue($dialog).Add($runtimeFile)
            $inheritanceType.GetField('runtimedatas', $flags).GetValue($dialog).Add($runtimeData)
            $runtimeSet = $inheritanceType.GetField('RuntimeSet', $flags).GetValue($dialog)
            $null = $runtimeSet.Items.Add('test')
            $runtimeSet.SelectedIndex = 0
            $inheritanceType.GetField('ProjectName', $flags).GetValue($dialog).Text = $case
            $inheritanceType.GetField('RootDir', $flags).GetValue($dialog).Text = $integrationRoot
            $observer = [MasaoSpaceExceptionObserver]::new()
            try { $inheritanceType.GetMethod('OK_Click', $flags).Invoke($dialog, @($null, [EventArgs]::Empty)) }
            finally { $observer.Dispose() }
            $projectFile = $inheritanceType.GetField('ProjectFile').GetValue($dialog)
            if ($dialog.DialogResult -ne [Windows.Forms.DialogResult]::OK -or !(Test-Path -LiteralPath $projectFile)) {
                throw "The $case game did not produce a project: $($observer.Last)"
            }
            $created = $projectType::ParseXML($projectFile)
            $time = $created.Config.Configurations | Where-Object Name -eq 'time_max' | Select-Object -First 1
            $pattern = $created.Config.Configurations | Where-Object Name -eq 'filename_pattern' | Select-Object -First 1
            if ($time.Value -cne '321' -or $pattern.Value -cne 'fixture.gif' -or
                !(Test-Path -LiteralPath (Join-Path (Split-Path -Parent $projectFile) 'fixture.gif'))) {
                throw "The $case game lost settings or downloaded assets."
            }
            if ($case -in @('standard', 'kani2') -and !$created.StageData.Strings[0].StartsWith('12')) {
                throw 'Standard map data was not imported.'
            }
            if ($case -eq 'advanced' -and (!$created.Use3rdMapData -or
                !$created.StageData.Strings[0].StartsWith('12,13,') -or
                !$created.LayerData[0].Strings[0].StartsWith('2,'))) {
                throw 'Advanced map layers were not imported.'
            }
        }
        finally { $dialog.Dispose() }
    }
}
finally {
    $global.GetField('config').GetValue($null).lastData.ProjDir = $lastProjectDirectory
    [IO.Directory]::Delete($integrationRoot, $true)
}

$runFlow = $control.GetMethod('RunPostFlowAsync', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($loginResult in @($true, $false)) {
    $flow = [MasaoSpaceTestPostFlow]::new()
    $login = [Func[Threading.Tasks.Task[bool]]]$flow.EnsureLogin
    $post = [Func[Threading.Tasks.Task]]$flow.Post
    $operation = $runFlow.Invoke($null, @($login, $post))
    if ($operation.IsCompleted -or $flow.PostCount -ne 0) { throw 'Posting must wait for login to finish.' }
    $flow.Login.SetResult($loginResult)
    $null = $operation.GetAwaiter().GetResult()
    if ($flow.PostCount -ne [int]$loginResult) { throw 'The post dialog must open only after successful login.' }
}

$verify = $apiType.GetMethod('VerifyWithClientAsync', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($scenario in @('success', 'login-error', 'session-error', 'http-error', 'missing-token', 'malformed-json', 'invalid-session')) {
    $handler = [MasaoSpaceFakeHandler]::new()
    switch ($scenario) {
        'login-error' { $handler.FailPath = '/api/user/login' }
        'session-error' { $handler.FailPath = '/api/user/mydata' }
        'http-error' { $handler.HttpFailPath = '/' }
        'missing-token' { $handler.InitialHtml = '<script id="initial-data" data-data="{}"></script>' }
        'malformed-json' { $handler.InitialHtml = '<script id="initial-data" data-data="{"></script>' }
        'invalid-session' { $handler.ResponsePath = '/api/user/mydata'; $handler.ResponseBody = '{"data":null}' }
    }
    $client = [Net.Http.HttpClient]::new($handler)
    $client.BaseAddress = [Uri]'https://masao.space/'
    try {
        $failed = $false
        try { $null = $verify.Invoke($null, @($client, 'example-user', 'example-password')).GetAwaiter().GetResult() }
        catch { $failed = $true }
        if ($failed -ne ($scenario -ne 'success')) { throw "Unexpected verification result: $scenario." }
        if ($scenario -eq 'success') {
            if (($handler.Paths -join ',') -cne '/,/api/user/login,/api/user/mydata' -or
                $handler.Bodies[1] -cne '_csrf=csrf-verify&user=example-user&password=example-password' -or
                $handler.Bodies[2] -cne '_csrf=csrf-verify') {
                throw 'Verification must use the token from the initial page for login and session confirmation.'
            }
        }
        if ($scenario -eq 'login-error' -and $handler.Paths.Count -ne 2) {
            throw 'A rejected login must not proceed to session confirmation.'
        }
    }
    finally { $client.Dispose() }
}

$credentialType = $assembly.GetType('MasaoPlus.MasaoSpaceCredentials')
$credentialFlags = [Reflection.BindingFlags]'Static,NonPublic'
$readCredential = $credentialType.GetMethod('Read', $credentialFlags)
$saveCredential = $credentialType.GetMethod('Save', $credentialFlags)
$deleteCredential = $credentialType.GetMethod('Delete', $credentialFlags)
$testTarget = 'Side:test:' + [Guid]::NewGuid().ToString()
try {
    if ($null -ne $readCredential.Invoke($null, @($testTarget))) { throw 'New test credential already exists.' }
    $null = $saveCredential.Invoke($null, @('test-user', 'test-あ-password', $testTarget))
    $saved = $readCredential.Invoke($null, @($testTarget))
    if ($saved.Item1 -cne 'test-user' -or $saved.Item2 -cne 'test-あ-password') { throw 'Credential round trip failed.' }
    $null = $saveCredential.Invoke($null, @('other-user', 'other-password', $testTarget))
    $saved = $readCredential.Invoke($null, @($testTarget))
    if ($saved.Item1 -cne 'other-user' -or $saved.Item2 -cne 'other-password') { throw 'Credential replacement failed.' }
    $null = $deleteCredential.Invoke($null, @($testTarget))
    if ($null -ne $readCredential.Invoke($null, @($testTarget))) { throw 'Credential deletion failed.' }
}
finally { $null = $deleteCredential.Invoke($null, @($testTarget)) }

$settingsType = $assembly.GetType('MasaoPlus.SideConfig')
$instanceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
$settingsTarget = 'Side:test:settings:' + [Guid]::NewGuid().ToString()
$saveSettingsCredentials = $settingsType.GetMethod('SaveMasaoSpaceCredentialsAsync', $instanceFlags)
$verifier = [MasaoSpaceTestVerifier]::new()
$verifyDelegate = [Func[string,string,Threading.Tasks.Task]]$verifier.Verify
$logoutDelegate = [Func[Threading.Tasks.Task]]$verifier.Logout
function New-TestSettings {
    $form = [Activator]::CreateInstance($settingsType, [Reflection.BindingFlags]'Instance,Public,NonPublic', $null, @($settingsTarget, $verifyDelegate, $logoutDelegate), $null)
    $form.ShowInTaskbar = $false
    $form.StartPosition = [Windows.Forms.FormStartPosition]::Manual
    $form.Location = [Drawing.Point]::new(-30000, -30000)
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    return $form
}
try {
    $settings = New-TestSettings
    try {
        $tabControl = $settingsType.GetField('tabControl1', $instanceFlags).GetValue($settings)
        $association = $settingsType.GetField('Regist', $instanceFlags).GetValue($settings)
        $settingsPage = $settingsType.GetField('masaoSpaceSettingsPage', $instanceFlags).GetValue($settings)
        $userBox = $settingsType.GetField('masaoSpaceUser', $instanceFlags).GetValue($settings)
        $passwordBox = $settingsType.GetField('masaoSpacePassword', $instanceFlags).GetValue($settings)
        $removeBox = $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings)
        $acceptButton = $settingsType.GetField('Accept', $instanceFlags).GetValue($settings)
        if ($tabControl.TabPages.IndexOf($settingsPage) -ne $tabControl.TabPages.IndexOf($association) + 1 -or
            !$passwordBox.UseSystemPasswordChar -or !$removeBox.Enabled -or
            $acceptButton.DialogResult -ne [Windows.Forms.DialogResult]::None) {
            throw 'The settings tab must follow file associations, mask passwords, and preserve validation before closing.'
        }
        $tabControl.SelectedTab = $settingsPage
        [Windows.Forms.Application]::DoEvents()
        $userBox.Text = ' test-user '
        $passwordBox.Text = 'test-password'
        if ($null -ne $readCredential.Invoke($null, @($settingsTarget))) { throw 'Editing credentials must not save before OK.' }
        $settingsType.GetField('Cancel', $instanceFlags).GetValue($settings).PerformClick()
        if ($settings.DialogResult -ne [Windows.Forms.DialogResult]::Cancel) { throw 'Cancel must dismiss the settings without saving.' }
    }
    finally { $settings.Dispose() }
    if ($null -ne $readCredential.Invoke($null, @($settingsTarget))) { throw 'Closing settings without OK must not save credentials.' }

    $settings = New-TestSettings
    try {
        $userBox = $settingsType.GetField('masaoSpaceUser', $instanceFlags).GetValue($settings)
        $passwordBox = $settingsType.GetField('masaoSpacePassword', $instanceFlags).GetValue($settings)
        $userBox.Text = ' test-user '
        $passwordBox.Text = 'test-password'
        $settingsType.GetField('Accept', $instanceFlags).GetValue($settings).PerformClick()
        if ($settings.DialogResult -ne [Windows.Forms.DialogResult]::OK) { throw 'Valid settings must close with OK.' }
    }
    finally { $settings.Dispose() }
    $saved = $readCredential.Invoke($null, @($settingsTarget))
    if ($saved.Item1 -cne 'test-user' -or $saved.Item2 -cne 'test-password') { throw 'Settings did not save the supplied credentials.' }

    $settings = New-TestSettings
    try {
        $userBox = $settingsType.GetField('masaoSpaceUser', $instanceFlags).GetValue($settings)
        $passwordBox = $settingsType.GetField('masaoSpacePassword', $instanceFlags).GetValue($settings)
        $removeBox = $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings)
        if ($userBox.Text -cne 'test-user' -or $passwordBox.Text -cne '' -or !$removeBox.Enabled) {
            throw 'Saved credentials must display the user without exposing the password.'
        }
        $previousCalls = $verifier.Calls
        $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
        if ($verifier.Calls -ne $previousCalls) { throw 'Unchanged credentials must not be reverified.' }
        $userBox.Text = 'different-user'
        try {
            $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
            throw 'Changing the user without a password must fail.'
        }
        catch {
            $exception = $_.Exception
            while ($null -ne $exception -and $exception -isnot [InvalidOperationException]) { $exception = $exception.InnerException }
            if ($null -eq $exception) { throw }
        }
        $saved = $readCredential.Invoke($null, @($settingsTarget))
        if ($saved.Item1 -cne 'test-user' -or $saved.Item2 -cne 'test-password') { throw 'Invalid edits must not alter saved credentials.' }
        $userBox.Text = 'test-user'
        $passwordBox.Text = 'x' * 1281
        try {
            $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
            throw 'An oversized password must fail.'
        }
        catch {
            $exception = $_.Exception
            while ($null -ne $exception -and $exception -isnot [InvalidOperationException]) { $exception = $exception.InnerException }
            if ($null -eq $exception) { throw }
        }
        $saved = $readCredential.Invoke($null, @($settingsTarget))
        if ($saved.Item1 -cne 'test-user' -or $saved.Item2 -cne 'test-password') { throw 'A rejected password must not alter saved credentials.' }
        $userBox.Text = 'different-user'
        $passwordBox.Text = 'different-password'
        $verifier.Fail = $true
        try {
            $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
            throw 'Rejected credentials must fail.'
        }
        catch {
            if ($_.Exception.ToString() -notmatch 'test verification failure') { throw }
        }
        finally { $verifier.Fail = $false }
        $saved = $readCredential.Invoke($null, @($settingsTarget))
        if ($saved.Item1 -cne 'test-user' -or $saved.Item2 -cne 'test-password') { throw 'Failed verification must preserve saved credentials.' }
        $passwordBox.Clear()
        $removeBox.Checked = $true
        if ($userBox.Enabled -or $passwordBox.Enabled) { throw 'Credential inputs must be disabled when deletion is selected.' }
        $settingsType.GetField('Cancel', $instanceFlags).GetValue($settings).PerformClick()
    }
    finally { $settings.Dispose() }
    if ($null -eq $readCredential.Invoke($null, @($settingsTarget))) { throw 'Cancelling deletion must preserve saved credentials.' }
    if ($verifier.LogoutCalls -ne 0) { throw 'Cancelling deletion must not sign out.' }

    $settings = New-TestSettings
    try {
        $userBox = $settingsType.GetField('masaoSpaceUser', $instanceFlags).GetValue($settings)
        $passwordBox = $settingsType.GetField('masaoSpacePassword', $instanceFlags).GetValue($settings)
        $userBox.Text = 'updated-user'
        $passwordBox.Text = 'updated-password'
        $verifier.Pending = [Threading.Tasks.TaskCompletionSource[bool]]::new()
        $previousCalls = $verifier.Calls
        $settingsType.GetField('Accept', $instanceFlags).GetValue($settings).PerformClick()
        $tabs = $settingsType.GetField('tabControl1', $instanceFlags).GetValue($settings)
        $accept = $settingsType.GetField('Accept', $instanceFlags).GetValue($settings)
        $cancel = $settingsType.GetField('Cancel', $instanceFlags).GetValue($settings)
        if ($accept.Enabled -or $cancel.Enabled -or $tabs.Enabled) { throw 'Settings must be locked during verification.' }
        $settingsType.GetMethod('Accept_Click', $instanceFlags).Invoke($settings, @($null, [EventArgs]::Empty))
        $settings.Close()
        if ($settings.IsDisposed -or $verifier.Calls -ne $previousCalls + 1) {
            throw 'Closing and repeated submissions must be blocked during verification.'
        }
        $null = $verifier.Pending.SetResult($true)
        for ($i = 0; $i -lt 100 -and $settings.DialogResult -ne [Windows.Forms.DialogResult]::OK; $i++) {
            [Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 10
        }
        if ($settings.DialogResult -ne [Windows.Forms.DialogResult]::OK) { throw 'Verified settings must close with OK.' }
    }
    finally { $verifier.Pending = $null; $settings.Dispose() }
    $saved = $readCredential.Invoke($null, @($settingsTarget))
    if ($saved.Item1 -cne 'updated-user' -or $saved.Item2 -cne 'updated-password') { throw 'Settings did not replace credentials.' }

    $settings = New-TestSettings
    try {
        $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings).Checked = $true
        $verifier.LogoutFail = $true
        try {
            $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
            throw 'A failed logout must be reported.'
        }
        catch {
            if ($_.Exception.ToString() -notmatch 'test logout failure') { throw }
        }
        if ($null -eq $readCredential.Invoke($null, @($settingsTarget))) {
            throw 'Credentials must remain available when logout fails.'
        }
    }
    finally { $verifier.LogoutFail = $false; $settings.Dispose() }

    $settings = New-TestSettings
    try {
        $previousLogouts = $verifier.LogoutCalls
        $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings).Checked = $true
        $settingsType.GetField('Accept', $instanceFlags).GetValue($settings).PerformClick()
        if ($settings.DialogResult -ne [Windows.Forms.DialogResult]::OK -or $verifier.LogoutCalls -ne $previousLogouts + 1) {
            throw 'Deleting credentials on OK must sign out.'
        }
    }
    finally { $settings.Dispose() }
    if ($null -ne $readCredential.Invoke($null, @($settingsTarget))) { throw 'Settings did not delete credentials on OK.' }

    $settings = New-TestSettings
    try {
        $removeBox = $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings)
        if (!$removeBox.Enabled) { throw 'Signing out must remain available when no credentials are saved.' }
        $previousLogouts = $verifier.LogoutCalls
        $removeBox.Checked = $true
        $null = $saveSettingsCredentials.Invoke($settings, @()).GetAwaiter().GetResult()
        if ($verifier.LogoutCalls -ne $previousLogouts + 1) { throw 'An existing session must be sign-outable without saved credentials.' }
    }
    finally { $settings.Dispose() }

    $settingsCulture = [Globalization.CultureInfo]::CurrentUICulture
    try {
        foreach ($culture in @('ja-JP', 'en-US')) {
            [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo($culture)
            foreach ($fontSize in @(9, 18)) {
                $settings = New-TestSettings
                $font = [Drawing.Font]::new($settings.Font.FontFamily, $fontSize)
                try {
                    $settings.Font = $font
                    $tabs = $settingsType.GetField('tabControl1', $instanceFlags).GetValue($settings)
                    $page = $settingsType.GetField('masaoSpaceSettingsPage', $instanceFlags).GetValue($settings)
                    $tabs.SelectedTab = $page
                    [Windows.Forms.Application]::DoEvents()
                    $layout = $page.Controls[0]
                    if (!$page.AutoScroll) { throw 'The settings tab must allow scrolling when text is enlarged.' }
                    foreach ($item in $layout.Controls) {
                        if ($item.Right -gt $layout.ClientSize.Width -or $item.Bottom -gt $layout.ClientSize.Height) {
                            throw "$culture at ${fontSize}pt: a settings control is clipped."
                        }
                        if ($item -is [Windows.Forms.TextBox] -and $item.Width -lt 100) {
                            throw "$culture at ${fontSize}pt: a settings field is too narrow."
                        }
                    }
                }
                finally { $settings.Dispose(); $font.Dispose() }
            }
        }
    }
    finally { [Globalization.CultureInfo]::CurrentUICulture = $settingsCulture }
}
finally { $null = $deleteCredential.Invoke($null, @($settingsTarget)) }

$cpd.where = (Resolve-Path "$PSScriptRoot\..\projects\sample").Path
$dialog = [Activator]::CreateInstance($dialogType, $true)
try {
    $grid = $dialogType.GetField('files', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($dialog)
    if ($dialogType.GetProperty('Hidden').GetValue($dialog) -or $grid.Rows.Count -eq 0 -or
        $dialog.Width -lt 1150 -or $dialog.Height -lt 1050) { throw 'The post dialog must be large enough, default to public, and list project resources.' }
    $hiddenBox = $dialogType.GetField('hidden', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($dialog)
    $hiddenBox.Checked = $true
    if (!$dialogType.GetProperty('Hidden').GetValue($dialog)) { throw 'The private option must remain selectable.' }
    foreach ($row in $grid.Rows) {
        if ($row.Cells[0].Value -eq $true) { throw 'Files must not be selected for upload without user action.' }
    }
}
finally { $dialog.Dispose() }
$postCulture = [Globalization.CultureInfo]::CurrentUICulture
try {
    foreach ($culture in @('ja-JP', 'en-US')) {
        [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo($culture)
        $startupType = $assembly.GetType('MasaoPlus.Dialogs.StartUp')
        $startup = [Activator]::CreateInstance($startupType)
        try {
            $command = $startupType.GetField('masaoSpaceImport', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($startup)
            $expected = if ($culture -eq 'en-US') { 'New project from your masao.space games' } else { 'masao.spaceの自分の作品から新規作成' }
            if ($command.Text -cne $expected -or !$startup.ClientRectangle.Contains($command.Bounds)) {
                throw "$culture startup must show the localized masao.space command."
            }
            $newProject = $startupType.GetField('CmdNewProj', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($startup)
            $inherit = $startupType.GetField('CmdInheritNew', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($startup)
            if ($command.Height -ne $newProject.Height -or $command.Height -ne $inherit.Height) {
                throw "$culture startup masao.space command must match the height of the other new project commands."
            }
            foreach ($other in $startup.Controls) {
                if ($other -ne $command -and $command.Bounds.IntersectsWith($other.Bounds)) {
                    throw "$culture startup masao.space command overlaps another control."
                }
            }
            $bold = [Drawing.Font]::new($command.Font, [Drawing.FontStyle]::Bold)
            try {
                $availableWidth = $command.Width - $command.LogicalToDeviceUnits(23)
                if ([Windows.Forms.TextRenderer]::MeasureText($command.Text, $bold).Width -gt $availableWidth -or
                    [Windows.Forms.TextRenderer]::MeasureText($command.Description, $command.Font).Width -gt $availableWidth) {
                    throw "$culture startup masao.space command text must not be clipped."
                }
            }
            finally { $bold.Dispose() }
        }
        finally { $startup.Dispose() }
        $dialog = [Activator]::CreateInstance($dialogType, $true)
        try {
            $dialog.ShowInTaskbar = $false
            $dialog.StartPosition = [Windows.Forms.FormStartPosition]::Manual
            $dialog.Location = [Drawing.Point]::new(-30000, -30000)
            $dialog.Show()
            [Windows.Forms.Application]::DoEvents()
            $layout = $dialog.Controls[0]
            foreach ($item in $layout.Controls) {
                if (!$layout.ClientRectangle.Contains($item.Bounds)) { throw "$culture post dialog has a clipped control." }
                if ($item -is [Windows.Forms.FlowLayoutPanel]) {
                    if (@($item.Controls | Where-Object { $_.DialogResult -eq [Windows.Forms.DialogResult]::Retry }).Count -ne 1) {
                        throw "$culture post dialog must offer account switching."
                    }
                    foreach ($button in $item.Controls) {
                        if (!$item.ClientRectangle.Contains($button.Bounds) -or $button.Width -lt $button.PreferredSize.Width) {
                            throw "$culture post dialog has a clipped button."
                        }
                    }
                }
            }
            $grid = $dialogType.GetField('files', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($dialog)
            $description = $dialogType.GetField('description', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($dialog)
            $expectedHeight = $dialog.LogicalToDeviceUnits(130)
            if ([Math]::Abs($description.Height - $expectedHeight) -gt $dialog.LogicalToDeviceUnits(6)) {
                throw "$culture post description field must be approximately 130 logical pixels high (actual: $($description.Height))."
            }
            if ($grid.Height -lt 100) { throw "$culture post dialog must leave room for the file list." }
            $dialog.Size = $dialog.MinimumSize
            [Windows.Forms.Application]::DoEvents()
            if ($description.Height -lt $expectedHeight - $dialog.LogicalToDeviceUnits(6) -or $grid.Height -lt 100) {
                throw "$culture post dialog must retain space for the description and file list at its minimum size."
            }
        }
        finally { $dialog.Dispose() }
    }
}
finally { [Globalization.CultureInfo]::CurrentUICulture = $postCulture }
$dialog = [Activator]::CreateInstance($dialogType, $true)
$timer = [Windows.Forms.Timer]::new()
try {
    $dialog.ShowInTaskbar = $false
    $dialog.StartPosition = [Windows.Forms.FormStartPosition]::Manual
    $dialog.Location = [Drawing.Point]::new(-30000, -30000)
    $titleBox = $dialogType.GetField('title', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($dialog)
    $titleBox.Text = 'retained title'
    $buttons = @($dialog.Controls[0].Controls | Where-Object { $_ -is [Windows.Forms.FlowLayoutPanel] })[0]
    $changeButton = @($buttons.Controls | Where-Object { $_.DialogResult -eq [Windows.Forms.DialogResult]::Retry })[0]
    $cancelButton = @($buttons.Controls | Where-Object { $_.DialogResult -eq [Windows.Forms.DialogResult]::Cancel })[0]
    $timer.Interval = 50
    $timer.Add_Tick({ $timer.Stop(); $changeButton.PerformClick() })
    $timer.Start()
    if ($dialog.ShowDialog() -ne [Windows.Forms.DialogResult]::Retry) { throw 'Account switching must return Retry.' }
    if ($titleBox.Text -cne 'retained title') { throw 'Switching accounts must preserve the draft.' }
    $timer.Dispose()
    $timer = [Windows.Forms.Timer]::new()
    $timer.Interval = 50
    $timer.Add_Tick({ $timer.Stop(); $cancelButton.PerformClick() })
    $timer.Start()
    if ($dialog.ShowDialog() -ne [Windows.Forms.DialogResult]::Cancel) { throw 'The post dialog must reopen after account switching.' }
}
finally { $timer.Dispose(); $dialog.Dispose() }
$loginDialogType = $assembly.GetType('MasaoPlus.MasaoSpaceLoginDialog')
$loginDialog = [Activator]::CreateInstance($loginDialogType, $true)
try {
    if ($loginDialogType.GetProperty('Remember', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($loginDialog)) {
        throw 'Credential storage must be opt-in.'
    }
}
finally { $loginDialog.Dispose() }

$originalCulture = [Globalization.CultureInfo]::CurrentUICulture
try {
    foreach ($culture in @('ja-JP', 'en-US')) {
        [Globalization.CultureInfo]::CurrentUICulture = [Globalization.CultureInfo]::GetCultureInfo($culture)
        foreach ($fontSize in @(9, 18)) {
            $loginDialog = [Activator]::CreateInstance($loginDialogType, $true)
            $font = [Drawing.Font]::new($loginDialog.Font.FontFamily, $fontSize)
            try {
                $loginDialog.Font = $font
                $loginDialog.ShowInTaskbar = $false
                $loginDialog.StartPosition = [Windows.Forms.FormStartPosition]::Manual
                $loginDialog.Location = [Drawing.Point]::new(-30000, -30000)
                $loginDialog.Show()
                [Windows.Forms.Application]::DoEvents()
                if ($loginDialog.ClientSize.Width -lt 700 -or $loginDialog.ClientSize.Height -lt 300) {
                    throw "$culture at ${fontSize}pt: the login dialog is smaller than the intended size."
                }
                $layout = $loginDialog.Controls[0]
                foreach ($item in $layout.Controls) {
                    if (!$layout.ClientRectangle.Contains($item.Bounds)) {
                        throw "$culture at ${fontSize}pt: $($item.GetType().Name) extends outside the login dialog."
                    }
                    if (($item -is [Windows.Forms.CheckBox] -or $item -is [Windows.Forms.Label]) -and
                        ($item.Width -lt $item.PreferredSize.Width -or $item.Height -lt $item.PreferredSize.Height)) {
                        throw "$culture at ${fontSize}pt: login dialog text is clipped."
                    }
                    if ($item -is [Windows.Forms.TextBox] -and
                        ($item.Width -lt 200 -or $item.Height -lt $item.PreferredHeight)) {
                        throw "$culture at ${fontSize}pt: a login field is too small."
                    }
                    if ($item -is [Windows.Forms.FlowLayoutPanel]) {
                        foreach ($button in $item.Controls) {
                            if (!$item.ClientRectangle.Contains($button.Bounds) -or
                                $button.Width -lt $button.PreferredSize.Width -or $button.Height -lt $button.PreferredSize.Height) {
                                throw "$culture at ${fontSize}pt: a login dialog button is clipped."
                            }
                        }
                    }
                }
            }
            finally { $loginDialog.Dispose(); $font.Dispose() }
        }
    }
}
finally { [Globalization.CultureInfo]::CurrentUICulture = $originalCulture }

if ($WebView) {
    $webViewDirectory = [IO.Directory]::CreateTempSubdirectory('SideWebViewTest-').FullName
    $previousWebViewDirectory = $env:WEBVIEW2_USER_DATA_FOLDER
    $env:WEBVIEW2_USER_DATA_FOLDER = $webViewDirectory
    try {
    $architecture = [System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString().ToLowerInvariant()
    $loaderDirectory = Join-Path (Split-Path (Resolve-Path -LiteralPath $AssemblyPath)) "runtimes\win-$architecture\native"
    $env:PATH = "$loaderDirectory;$env:PATH"
    $mainType = $assembly.GetType('MasaoPlus.MainWindow')
    $oldMain = $global.GetField('MainWnd').GetValue($null)
    $runtimeBeforeMain = $cpd.runtime
    try {
        $cpd.runtime = $null
        $main = [Activator]::CreateInstance($mainType)
    }
    finally { $cpd.runtime = $runtimeBeforeMain }
    try {
        $fileMenu = $mainType.GetField('MFile', $instanceFlags).GetValue($main)
        $toolbar = $mainType.GetField('GuiEditorTool', $instanceFlags).GetValue($main)
        $tabs = $mainType.GetField('EditTab', $instanceFlags).GetValue($main)
        $menu = $fileMenu.DropDownItems.Find('MasaoSpacePostMenu', $false)
        $button = $toolbar.Items.Find('MasaoSpacePostButton', $false)
        $newFromOther = $mainType.GetField('他の方法で新規MToolStripMenuItem', $instanceFlags).GetValue($main)
        if ($newFromOther.DropDownItems.Find('MasaoSpaceImportMenu', $false).Count -ne 1) {
            throw 'The import command must appear under the alternative new-project menu.'
        }
        if ($menu.Count -ne 1 -or $button.Count -ne 1 -or $null -eq $menu[0].Image -or $null -eq $button[0].Image) {
            throw 'The post command must appear in both the menu and graphical toolbar with an icon.'
        }
        $menuIndex = $fileMenu.DropDownItems.IndexOf($menu[0])
        $buttonIndex = $toolbar.Items.IndexOf($button[0])
        if ($fileMenu.DropDownItems[$menuIndex - 1] -isnot [Windows.Forms.ToolStripSeparator] -or
            $fileMenu.DropDownItems[$menuIndex + 1] -isnot [Windows.Forms.ToolStripSeparator] -or
            $fileMenu.DropDownItems[$menuIndex - 2].Name -cne 'MOutput' -or
            $fileMenu.DropDownItems[$menuIndex + 2].Name -cne 'MExit' -or
            $toolbar.Items[$buttonIndex - 1] -isnot [Windows.Forms.ToolStripSeparator]) {
            throw 'The post menu and toolbar separators must be in the requested positions.'
        }
        if (@($tabs.TabPages | Where-Object { $_.Text -like '*masao.space*' }).Count -ne 0) {
            throw 'Posting must not add a separate editor tab.'
        }
        $integratedBrowser = $mainType.GetField('IntegrateBrowser', $instanceFlags).GetValue($main)
        $testBrowser = $integratedBrowser.GetType().GetField('Browser', $instanceFlags).GetValue($integratedBrowser)
        $timer = [Diagnostics.Stopwatch]::StartNew()
        while ($null -eq $testBrowser.CoreWebView2 -and $timer.Elapsed.TotalSeconds -lt 30) {
            [Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 50
        }
        if ($null -eq $testBrowser.CoreWebView2) { throw 'The main window browser did not initialize.' }
        if ($testBrowser.CoreWebView2.Environment.UserDataFolder -cne $webViewDirectory) {
            throw 'WebView tests must use an isolated browser profile.'
        }
    }
    finally { $main.Dispose(); $global.GetField('MainWnd').SetValue($null, $oldMain) }
    $form = [Windows.Forms.Form]::new()
    $form.ShowInTaskbar = $false
    $form.StartPosition = [Windows.Forms.FormStartPosition]::Manual
    $form.Location = [Drawing.Point]::new(-30000, -30000)
    $form.Size = [Drawing.Size]::new(1000, 700)
    $ui = [Activator]::CreateInstance($control, $true)
    $ui.Dock = [Windows.Forms.DockStyle]::Fill
    $form.Controls.Add($ui)
    try {
        $form.Show()
        $initialization = $control.GetMethod('OpenAsync').Invoke($ui, @())
        $browser = $control.GetField('browser', [Reflection.BindingFlags]'Instance,NonPublic').GetValue($ui)
        $timer = [Diagnostics.Stopwatch]::StartNew()
        do {
            [Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 100
        } while (($null -eq $browser.CoreWebView2 -or !$initialization.IsCompleted -or $browser.CoreWebView2.DocumentTitle -notlike '*masao.space*') -and $timer.Elapsed.TotalSeconds -lt 45)
        if ($null -eq $browser.CoreWebView2 -or !$initialization.IsCompletedSuccessfully -or $browser.CoreWebView2.DocumentTitle -notlike '*masao.space*') {
            $source = if ($null -ne $browser.CoreWebView2) { $browser.CoreWebView2.Source } else { '(not initialized)' }
            $title = if ($null -ne $browser.CoreWebView2) { $browser.CoreWebView2.DocumentTitle } else { '' }
            throw "The posting page did not load in WebView2 (source: $source; title: $title; initialization: $($initialization.Status); error: $($initialization.Exception))."
        }
        if ($browser.CoreWebView2.Environment.UserDataFolder -cne $webViewDirectory) {
            throw 'The posting WebView must use an isolated test profile.'
        }
        if (-not [object]::ReferenceEquals($initialization, $control.GetMethod('OpenAsync').Invoke($ui, @()))) {
            throw 'Reopening the tab must not reset the posting page.'
        }
        $tokenCheck = $browser.ExecuteScriptAsync("location.origin === 'https://masao.space' && !!document.getElementById('initial-data') && typeof JSON.parse(document.getElementById('initial-data').dataset.data).csrfToken === 'string'")
        $timer.Restart()
        while (!$tokenCheck.IsCompleted -and $timer.Elapsed.TotalSeconds -lt 15) {
            [Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 50
        }
        if (!$tokenCheck.IsCompletedSuccessfully -or $tokenCheck.Result -cne 'true') { throw 'The site did not expose a CSRF token to its own page.' }
        $sessionTask = $control.GetMethod('CreateSessionAsync', [Reflection.BindingFlags]'Instance,NonPublic').Invoke($ui, @())
        $timer.Restart()
        while (!$sessionTask.IsCompleted -and $timer.Elapsed.TotalSeconds -lt 15) {
            [Windows.Forms.Application]::DoEvents()
            Start-Sleep -Milliseconds 50
        }
        if (!$sessionTask.IsCompletedSuccessfully) { throw "Could not create an anonymous site session: $($sessionTask.Exception)" }
        $session = $sessionTask.GetAwaiter().GetResult()
        try {
            $browserApi = [Activator]::CreateInstance($apiType, [Reflection.BindingFlags]'Instance,NonPublic,Public', $null,
                @($session.Item1, $session.Item4), $null)
            $fetch = $getGame.Invoke($browserApi, @(1))
            $timer.Restart()
            while (!$fetch.IsCompleted -and $timer.Elapsed.TotalSeconds -lt 30) {
                [Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 50
            }
            if (!$fetch.IsCompletedSuccessfully -or $null -eq $fetch.Result['game']) {
                throw "The WebView session could not fetch a public game: $($fetch.Exception)"
            }
        }
        finally { $session.Item1.Dispose() }
        Write-Host "WebView2 loaded $($browser.CoreWebView2.DocumentTitle)."
    }
    finally { $form.Dispose() }
    $logoutTarget = 'Side:test:logout:' + [Guid]::NewGuid().ToString()
    try {
        $null = $saveCredential.Invoke($null, @('test-user', 'test-password', $logoutTarget))
        $settings = [Activator]::CreateInstance($settingsType, [Reflection.BindingFlags]'Instance,Public,NonPublic', $null,
            @($logoutTarget, $verifyDelegate), $null)
        try {
            $settings.ShowInTaskbar = $false
            $settings.StartPosition = [Windows.Forms.FormStartPosition]::Manual
            $settings.Location = [Drawing.Point]::new(-30000, -30000)
            $settings.Show()
            [Windows.Forms.Application]::DoEvents()
            $settingsType.GetField('masaoSpaceRemove', $instanceFlags).GetValue($settings).Checked = $true
            $signOut = $saveSettingsCredentials.Invoke($settings, @())
            $timer = [Diagnostics.Stopwatch]::StartNew()
            while (!$signOut.IsCompleted -and $timer.Elapsed.TotalSeconds -lt 60) {
                [Windows.Forms.Application]::DoEvents()
                Start-Sleep -Milliseconds 50
            }
            if (!$signOut.IsCompletedSuccessfully -or $null -ne $readCredential.Invoke($null, @($logoutTarget))) {
                throw "Signing out with an isolated WebView profile failed: $($signOut.Exception)"
            }
        }
        finally { $settings.Dispose() }
    }
    finally { $null = $deleteCredential.Invoke($null, @($logoutTarget)) }
    }
    finally {
        $env:WEBVIEW2_USER_DATA_FOLDER = $previousWebViewDirectory
        $deadline = [DateTime]::UtcNow.AddSeconds(15)
        while ([IO.Directory]::Exists($webViewDirectory)) {
            try { [IO.Directory]::Delete($webViewDirectory, $true) }
            catch [IO.IOException] {
                if ([DateTime]::UtcNow -ge $deadline) { throw }
                Start-Sleep -Milliseconds 250
            }
        }
    }
}
Write-Host 'masao.space export tests passed.'
