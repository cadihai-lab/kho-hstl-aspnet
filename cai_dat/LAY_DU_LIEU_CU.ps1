<# Chạy trên máy ĐANG CÓ bản cũ (Django + PostgreSQL): chỉ đọc, gom dữ liệu và tệp đính kèm vào một tệp zip để mang sang máy chủ mới. #>
param([string]$DuAn = "", [switch]$KhongHoi)
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
if (-not $DuAn) { $DuAn = "C:\kho-hstl"; if (-not (Test-Path "$DuAn\.env")) { $DuAn = Read-Host "Không thấy C:\kho-hstl\.env. Gõ đường dẫn thư mục cài bản cũ" } }
$tepEnv = Join-Path $DuAn ".env"
if (-not (Test-Path $tepEnv)) { throw "Không thấy $tepEnv" }
$media = ((Get-Content -Encoding UTF8 $tepEnv | Where-Object { $_ -like "MEDIA_ROOT=*" } | Select-Object -First 1) -replace '^MEDIA_ROOT=', '').Trim()
if (-not $media) { $media = Join-Path $DuAn "media" }
$ra = Join-Path $PSScriptRoot "du_lieu_cu_$(Get-Date -Format 'yyyyMMdd_HHmm').zip"
& (Join-Path $PSScriptRoot "ung_dung\KhoHstl.exe") xuat-du-lieu-cu --env $tepEnv --tep-nguon $media --ra $ra | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Lấy dữ liệu không thành công" }
Write-Host ""
Write-Host "XONG. Chép tệp này vào cạnh CAI_DAT.bat trên máy chủ mới:" -ForegroundColor Green
Write-Host $ra -ForegroundColor Green
Write-Host "Tệp chứa toàn bộ dữ liệu kho: chỉ chép bằng USB của cơ quan, xóa sau khi cài xong. Từ lúc này đừng nhập thêm vào bản cũ." -ForegroundColor Yellow
