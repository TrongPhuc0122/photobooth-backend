<#
.SYNOPSIS
  Smoke test API Photobooth dựa trên swagger.json (không phải liệt kê tay endpoint).

.DESCRIPTION
  1. Lấy danh sách endpoint từ swagger.json:
       -SwaggerFile  (file có sẵn)  hoặc
       -SwaggerUrl   (mặc định: server local http://localhost:5092 chạy profile "http" trong launchSettings.json)
     Không lấy được thì dùng spec cũ trong postman/specs (có cảnh báo vì có thể thiếu endpoint mới).
  2. Tự dò prefix đúng của URL deploy (có cần thêm /api hay không).
  3. Hỏi username + mật khẩu admin lúc chạy (hoặc truyền -UserName / -Password). Hỗ trợ 2FA (OTP).
  4. Gọi TẤT CẢ endpoint GET trong swagger. Endpoint có {id} lấy id từ API danh sách tương ứng.
     Endpoint POST/PUT/DELETE KHÔNG gọi (tránh sửa dữ liệu production) nhưng vẫn liệt kê trong báo cáo.
  5. In kết quả và ghi file CSV.

.EXAMPLE
  # Bước 1 (terminal khác): chạy server local để có swagger mới nhất
  dotnet run --project API --launch-profile http
  # Bước 2: test production
  .\tools\smoke-test-api.ps1

.EXAMPLE
  # Chỉ xem script sẽ gọi những gì, không đăng nhập, không gọi server deploy
  .\tools\smoke-test-api.ps1 -DryRun
#>
param(
    [string]$BaseUrl = "https://next.nhgorganization.com/server/photobooth/api",
    [string]$SwaggerUrl = "http://localhost:5092/swagger/v1/swagger.json",
    [string]$SwaggerFile = "",
    [string]$UserName = "",
    [string]$Password = "",
    [int]$PageSize = 10,
    [string]$OutCsv = "",
    # Bản deploy chưa có auth: bỏ đăng nhập + bỏ các nhóm endpoint chưa có trên server
    [switch]$NoAuth,
    [string[]]$ExcludeTags = @(),
    [switch]$DryRun
)
if ($NoAuth -and -not $PSBoundParameters.ContainsKey("ExcludeTags")) { $ExcludeTags = @("Auth", "Accounts") }

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$BaseUrl = $BaseUrl.TrimEnd('/')
$RepoRoot = Split-Path $PSScriptRoot -Parent

# ==================================================================
# Helpers
# ==================================================================
function Invoke-Api {
    param([string]$Method = "GET", [string]$Url, [object]$Body = $null, [string]$Token = "")
    $headers = @{}
    if ($Token) { $headers["Authorization"] = "Bearer $Token" }
    $params = @{ Method = $Method; Uri = $Url; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 30 }
    if ($null -ne $Body) {
        $params["Body"] = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 10))
        $params["ContentType"] = "application/json; charset=utf-8"
    }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    try {
        $r = Invoke-WebRequest @params
        $sw.Stop()
        $text = $r.Content
        if ($text -is [byte[]]) { $text = "<binary $($text.Length) bytes>" }
        return [pscustomobject]@{ Status = [int]$r.StatusCode; Body = $text; Ms = $sw.ElapsedMilliseconds; Error = "" }
    }
    catch {
        $sw.Stop()
        $status = 0
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        $body = ""
        if ($_.ErrorDetails -and $_.ErrorDetails.Message) { $body = $_.ErrorDetails.Message }
        $err = if ($status -eq 0) { $_.Exception.Message } else { "" }
        return [pscustomobject]@{ Status = $status; Body = $body; Ms = $sw.ElapsedMilliseconds; Error = $err }
    }
}

function ConvertFrom-JsonSafe([string]$text) {
    if ([string]::IsNullOrWhiteSpace($text)) { return $null }
    try { return $text | ConvertFrom-Json } catch { return $null }
}

function Get-ShortMessage([string]$Body) {
    if (-not $Body) { return "" }
    $data = ConvertFrom-JsonSafe $Body
    if ($data -and $data.PSObject.Properties.Name -contains "message") { return "$($data.message)" }
    if ($data -and $data.PSObject.Properties.Name -contains "title") { return "$($data.title)" }
    if ($Body.Length -gt 120) { return $Body.Substring(0, 120) + "..." }
    return $Body
}

# Phần tử đầu tiên của response: PagedResult.items, mảng, hoặc chính object
function Get-FirstItem([string]$Json) {
    $data = ConvertFrom-JsonSafe $Json
    if ($null -eq $data) { return $null }
    if ($data -is [array]) { if ($data.Count -gt 0) { return $data[0] } else { return $null } }
    if ($data.PSObject.Properties.Name -contains "items") {
        $items = @($data.items)
        if ($items.Count -gt 0) { return $items[0] } else { return $null }
    }
    return $data
}

# Tìm giá trị cho tham số path {param} trong 1 item, dựa vào tên resource (vd Booths -> boothId)
function Find-ParamValue($Item, [string]$Param, [string]$Resource) {
    if ($null -eq $Item) { return $null }
    $res = $Resource.ToLower()
    $singulars = @($res, $res.TrimEnd('s'), ($res -replace 'es$', ''))
    $names = New-Object System.Collections.Generic.List[string]
    $names.Add($Param)
    foreach ($s in $singulars) {
        if ($Param.ToLower().StartsWith($s) -and $Param.Length -gt $s.Length) { $names.Add($Param.Substring($s.Length)) } # voucherCode -> Code
        $names.Add("${s}Id")
    }
    $names.Add("id")
    foreach ($n in $names) {
        $p = $Item.PSObject.Properties | Where-Object { $_.Name -ieq $n } | Select-Object -First 1
        if ($p -and $null -ne $p.Value -and "$($p.Value)" -ne "") { return "$($p.Value)" }
    }
    return $null
}

# ==================================================================
# 1. Đọc swagger
# ==================================================================
Write-Host "== Đọc swagger ==" -ForegroundColor Cyan
$spec = $null
$specSource = ""
if ($SwaggerFile) {
    $spec = [IO.File]::ReadAllText((Resolve-Path $SwaggerFile), [Text.Encoding]::UTF8) | ConvertFrom-Json
    $specSource = $SwaggerFile
}
else {
    $urls = @($SwaggerUrl, "$BaseUrl/swagger/v1/swagger.json", "$($BaseUrl -replace '/api$','')/swagger/v1/swagger.json") | Select-Object -Unique
    foreach ($u in $urls) {
        $r = Invoke-Api -Url $u
        Write-Host ("  {0} -> {1}" -f $u, $(if ($r.Status) { $r.Status } else { "không kết nối được" }))
        if ($r.Status -eq 200 -and ($s = ConvertFrom-JsonSafe $r.Body) -and $s.paths) { $spec = $s; $specSource = $u; break }
    }
    if (-not $spec) {
        $fallback = Get-ChildItem (Join-Path $RepoRoot "postman\specs") -Recurse -Filter index.json -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if (-not $fallback) {
            Write-Host "Không lấy được swagger. Chạy server local trước: dotnet run --project API --launch-profile http" -ForegroundColor Red
            exit 1
        }
        Write-Host "  CẢNH BÁO: không lấy được swagger mới, dùng spec cũ $($fallback.FullName) (có thể thiếu endpoint)." -ForegroundColor Yellow
        Write-Host "  Để có đủ endpoint: chạy 'dotnet run --project API --launch-profile http' ở terminal khác rồi chạy lại." -ForegroundColor Yellow
        $spec = [IO.File]::ReadAllText($fallback.FullName, [Text.Encoding]::UTF8) | ConvertFrom-Json
        $specSource = $fallback.FullName
    }
}

# Gom tất cả operation
$ops = New-Object System.Collections.Generic.List[object]
foreach ($pathProp in $spec.paths.PSObject.Properties) {
    foreach ($opProp in $pathProp.Value.PSObject.Properties) {
        $method = $opProp.Name.ToUpper()
        if ($method -notin @("GET", "POST", "PUT", "DELETE", "PATCH")) { continue }
        $op = $opProp.Value
        if ($op.tags -and ($ExcludeTags -contains $op.tags[0])) { continue }
        $parameters = @()
        if ($op.PSObject.Properties.Name -contains "parameters") { $parameters = @($op.parameters) }
        $anonymous = ($op.PSObject.Properties.Name -contains "security") -and (@($op.security).Count -eq 0)
        $ops.Add([pscustomobject]@{
            Method = $method; Path = $pathProp.Name; Params = $parameters; Anonymous = $anonymous
            Tag = $(if ($op.tags) { $op.tags[0] } else { "" })
        })
    }
}
$getOps = @($ops | Where-Object Method -eq "GET" | Sort-Object { ([regex]::Matches($_.Path, "\{")).Count }, Path)
$writeOps = @($ops | Where-Object Method -ne "GET" | Sort-Object Tag, Path, Method)
Write-Host ("  Nguồn: {0}" -f $specSource)
if ($ExcludeTags) { Write-Host ("  Bỏ qua nhóm: {0}" -f ($ExcludeTags -join ", ")) }
Write-Host ("  Tổng {0} endpoint: {1} GET (sẽ gọi), {2} POST/PUT/DELETE (chỉ liệt kê)" -f $ops.Count, $getOps.Count, $writeOps.Count) -ForegroundColor Green

if ($DryRun) {
    Write-Host "`n== DryRun: các endpoint GET sẽ gọi ==" -ForegroundColor Cyan
    $getOps | ForEach-Object { Write-Host ("  GET {0}{1}" -f $_.Path, $(if ($_.Anonymous) { "  (anonymous)" } else { "" })) }
    Write-Host "`n== Endpoint ghi dữ liệu (không gọi) ==" -ForegroundColor Yellow
    $writeOps | ForEach-Object { Write-Host ("  {0,-6} {1}" -f $_.Method, $_.Path) }
    exit 0
}

# ==================================================================
# 2. Dò prefix: spec path bắt đầu bằng /api/...
#    Thử BaseUrl + /api/Setting  và  (BaseUrl bỏ đuôi /api) + /api/Setting
# ==================================================================
Write-Host "`n== Dò prefix URL ==" -ForegroundColor Cyan
$Root = $null
foreach ($candidate in (@($BaseUrl, ($BaseUrl -replace '/api$', '')) | Select-Object -Unique)) {
    $probe = Invoke-Api -Url "$candidate/api/Setting"
    Write-Host ("  {0}/api/Setting -> {1}" -f $candidate, $(if ($probe.Status) { $probe.Status } else { $probe.Error }))
    if ($probe.Status -ge 200 -and $probe.Status -lt 500 -and $probe.Status -ne 404) { $Root = $candidate; break }
}
if (-not $Root) {
    Write-Host "Không tìm được prefix đúng (đều lỗi / 404). Kiểm tra lại BaseUrl hoặc reverse proxy." -ForegroundColor Red
    exit 1
}
Write-Host "  => URL = $Root + <path trong swagger>" -ForegroundColor Green

# ==================================================================
# 3. Đăng nhập
# ==================================================================
$Token = ""
if ($NoAuth) {
    Write-Host "`n== Bỏ qua đăng nhập (-NoAuth) ==" -ForegroundColor Cyan
}
else {
Write-Host "`n== Đăng nhập ==" -ForegroundColor Cyan
if (-not $UserName) { $UserName = Read-Host "Username" }
$plainPwd = if ($Password) { $Password } else { Read-Host "Password" }

$login = Invoke-Api -Method POST -Url "$Root/api/Auth/Login" -Body @{ userName = $UserName; password = $plainPwd }
$plainPwd = $null
$auth = ConvertFrom-JsonSafe $login.Body
if ($login.Status -eq 200 -and $auth.twoFactorEnabled -and -not $auth.accessToken) {
    $otp = Read-Host "Tài khoản bật 2FA, nhập mã OTP đã gửi về email"
    $login = Invoke-Api -Method POST -Url "$Root/api/Auth/Login2FA" -Body @{ userName = $UserName; code = $otp }
    $auth = ConvertFrom-JsonSafe $login.Body
}
$Token = ""
if ($login.Status -eq 404 -and -not $login.Body) {
    # 404 body rỗng = server không có route /api/Auth/Login (không phải sai tài khoản)
    Write-Host "  Server deploy KHÔNG có endpoint /api/Auth/Login (404) => bản deploy cũ hơn code hiện tại." -ForegroundColor Yellow
    Write-Host "  Tiếp tục test KHÔNG có token; endpoint 404 bên dưới là endpoint chưa có trên bản deploy." -ForegroundColor Yellow
}
elseif ($login.Status -ne 200 -or -not $auth.accessToken) {
    Write-Host "Đăng nhập thất bại: HTTP $($login.Status) $(Get-ShortMessage $login.Body) $($login.Error)" -ForegroundColor Red
    exit 1
}
else {
    $Token = $auth.accessToken
    Write-Host "  Đăng nhập OK" -ForegroundColor Green
}
}

# ==================================================================
# 4. Gọi các endpoint GET
# ==================================================================
Write-Host "`n== Gọi $($getOps.Count) endpoint GET ==" -ForegroundColor Cyan
$responses = @{}   # path (không query) -> body, để lấy id cho endpoint chi tiết
$results = New-Object System.Collections.Generic.List[object]

function Add-Result($Result, $Method, $Path, $Status, $Ms, $Note) {
    $row = [pscustomobject]@{ Result = $Result; Status = $Status; Ms = $Ms; Method = $Method; Endpoint = $Path; Note = $Note }
    $results.Add($row)
    $color = switch ($Result) { "OK" { "Green" } "FAIL" { "Red" } default { "DarkGray" } }
    Write-Host ("  {0,-4} {1,3} {2,6} {3} {4}  {5}" -f $Result, $Status, $(if ($Ms -ne "") { "${Ms}ms" } else { "" }), $Method, $Path, $Note) -ForegroundColor $color
}

foreach ($op in $getOps) {
    $path = $op.Path
    $skip = ""

    # Tham số path
    foreach ($p in @($op.Params | Where-Object { $_.in -eq "path" })) {
        if ($path -match "/share/\{") { $skip = "Cần token chia sẻ thật (lấy từ link share)"; break }
        $prefix = $path.Substring(0, $path.IndexOf("{$($p.name)}")).TrimEnd('/')
        $value = $null
        # Đi ngược lên các cấp: /api/Vouchers/code -> /api/Vouchers
        $probePath = $prefix
        while (-not $value -and $probePath -match "^/api/[^/]+") {
            if ($responses.ContainsKey($probePath)) {
                $resource = ($probePath -split '/')[2]
                $value = Find-ParamValue (Get-FirstItem $responses[$probePath]) $p.name $resource
            }
            if ($probePath -notmatch "/[^/]+/[^/]+/") { break }
            $probePath = $probePath.Substring(0, $probePath.LastIndexOf('/'))
        }
        if (-not $value) { $skip = "Không có dữ liệu để lấy {$($p.name)} (danh sách rỗng hoặc không có API danh sách)"; break }
        $path = $path.Replace("{$($p.name)}", [uri]::EscapeDataString($value))
    }

    # Tham số query: chỉ thêm phân trang; tham số bắt buộc khác thì bỏ qua
    $query = @()
    foreach ($p in @($op.Params | Where-Object { $_.in -eq "query" })) {
        if ($p.name -ieq "PageSize") { $query += "PageSize=$PageSize" }
        elseif ($p.name -ieq "Index") { $query += "Index=0" }
        elseif ($p.required) { $skip = "Thiếu tham số query bắt buộc: $($p.name)" }
    }

    if ($skip) { Add-Result "SKIP" "GET" $op.Path "" "" $skip; continue }

    $url = "$Root$path" + $(if ($query) { "?" + ($query -join "&") } else { "" })
    $r = Invoke-Api -Url $url -Token $(if ($op.Anonymous) { "" } else { $Token })
    $ok = $r.Status -ge 200 -and $r.Status -lt 300
    if ($ok -and -not ($op.Path -match "\{")) { $responses[$op.Path] = $r.Body }
    $note = if ($ok) { "" } elseif ($r.Error) { $r.Error } elseif ($r.Status -eq 404 -and -not $r.Body) { "Route không tồn tại trên server deploy" } else { Get-ShortMessage $r.Body }
    if ($ok -and $op.Anonymous) { $note = "(anonymous)" }
    Add-Result $(if ($ok) { "OK" } else { "FAIL" }) "GET" $path $r.Status $r.Ms $note
}

foreach ($op in $writeOps) {
    $results.Add([pscustomobject]@{ Result = "NOT RUN"; Status = ""; Ms = ""; Method = $op.Method; Endpoint = $op.Path; Note = "Ghi dữ liệu - test tay trong Postman" })
}

# ==================================================================
# 5. Tổng kết
# ==================================================================
$count = { param($r) @($results | Where-Object Result -eq $r).Count }
Write-Host ("`n== Tổng kết GET: {0} OK, {1} FAIL, {2} SKIP ==" -f (& $count "OK"), (& $count "FAIL"), (& $count "SKIP")) -ForegroundColor Cyan

Write-Host "`n== $($writeOps.Count) endpoint ghi dữ liệu (KHÔNG gọi) - checklist test tay trong Postman ==" -ForegroundColor Yellow
$writeOps | ForEach-Object { Write-Host ("  [ ] {0,-6} {1}{2}" -f $_.Method, $_.Path, $(if ($_.Anonymous) { "  (anonymous)" } else { "" })) -ForegroundColor Yellow }

if (-not $OutCsv) { $OutCsv = Join-Path $PSScriptRoot ("api-smoke-{0:yyyyMMdd-HHmmss}.csv" -f (Get-Date)) }
$results | Export-Csv -Path $OutCsv -NoTypeInformation -Encoding UTF8
Write-Host "`nĐã ghi kết quả: $OutCsv"

if ((& $count "FAIL") -gt 0) { exit 2 }
