<# Phục hồi từ một thư mục sao lưu (bấm đúp PHUC_HOI.bat). Nạp vào CSDL mới rồi chuyển chương trình sang CSDL đó; CSDL đang dùng giữ nguyên. #>
param([string]$Nguon = "", [switch]$KhongHoi)
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$Goc = $PSScriptRoot; $Exe = Join-Path $Goc "ung_dung\KhoHstl.exe"; $Ten = "KhoHSTL"
Import-Module WebAdministration
if (-not $Nguon) {
    $ds = @(Get-ChildItem -Directory (Join-Path $Goc "sao_luu") -Filter "20*" | Sort-Object Name -Descending | Select-Object -First 20)
    if (-not $ds) { throw "Chưa có bản sao lưu nào trong $Goc\sao_luu" }
    for ($i = 0; $i -lt $ds.Count; $i++) { Write-Host "$($i + 1). $($ds[$i].Name)" }
    $chon = Read-Host "Gõ số thứ tự bản muốn phục hồi (hoặc đường dẫn thư mục sao lưu khác)"
    $Nguon = if ($chon -match '^\d+$') { $ds[[int]$chon - 1].FullName } else { $chon }
}
if (-not $KhongHoi -and (Read-Host "Mọi thứ nhập SAU bản $(Split-Path -Leaf $Nguon) sẽ không còn trên chương trình. Gõ PHUC HOI rồi Enter để làm") -ne "PHUC HOI") { Write-Host "Đã hủy."; exit }
if ((Get-WebAppPoolState $Ten).Value -ne "Stopped") { Stop-WebAppPool $Ten }
try {
    & $Exe phuc-hoi --tu $Nguon | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Phục hồi không thành công, chương trình vẫn dùng dữ liệu cũ." }
    & $Exe cap-quyen --tai-khoan "IIS APPPOOL\$Ten" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Không cấp được quyền cho chương trình web." }
} finally {
    for ($i = 0; $i -lt 30 -and (Get-WebAppPoolState $Ten).Value -ne "Stopped"; $i++) { Start-Sleep 1 }
    Start-WebAppPool $Ten
}
Write-Host "PHỤC HỒI XONG." -ForegroundColor Green
