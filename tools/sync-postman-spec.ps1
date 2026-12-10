# Tải swagger.json từ API đang chạy vào file spec Postman (thay cho copy-paste).
# Sau đó trong Postman: mở collection API-1 > "Sync with spec" (hoặc Postman tự báo spec thay đổi).
#
# Dùng:  .\tools\sync-postman-spec.ps1
#        .\tools\sync-postman-spec.ps1 -BaseUrl https://localhost:7245 -Spec API
param(
    [string]$BaseUrl = "http://localhost:5092",
    [string]$Spec = "API-1"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root "postman\specs\$Spec\index.json"

if (-not (Test-Path (Split-Path -Parent $target))) {
    throw "Không thấy thư mục spec: $(Split-Path -Parent $target)"
}

$url = "$BaseUrl/swagger/v1/swagger.json"
Write-Host "Tải $url"
try {
    $json = (Invoke-WebRequest -Uri $url -UseBasicParsing).Content
}
catch {
    throw "Không tải được swagger.json. API đã chạy ở môi trường Development chưa? ($($_.Exception.Message))"
}

# Ghi UTF-8 không BOM
[System.IO.File]::WriteAllText($target, $json, (New-Object System.Text.UTF8Encoding $false))
Write-Host "Đã cập nhật $target"
