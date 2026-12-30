<# Thử bộ cài trên máy Windows sạch của GitHub (chạy sau CAI_DAT.ps1). KHÔNG chạy trên máy thật: có nạp dữ liệu giả. #>
param([string]$Goi, [string]$Lay)
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8
if (-not $env:GITHUB_ACTIONS) { throw "Chỉ chạy trên GitHub Actions" }
$Exe = "C:\KhoHSTL\ung_dung\KhoHstl.exe"; $L = "https://localhost"; $Banh = "$env:TEMP\thu.cookie"
function Dat($dung, $viec) { if ($dung) { Write-Host "ĐẠT  $viec" -ForegroundColor Green } else { throw "KHÔNG ĐẠT: $viec" } }
function Mo($duong, $them = @()) {
    $tep = "$env:TEMP\thu.html"
    $ma = & curl.exe -sk -b $Banh -c $Banh -L -o $tep -w "%{http_code} %{url_effective}" "$L$duong" @them
    $script:Than = [IO.File]::ReadAllText($tep, [Text.Encoding]::UTF8); return $ma
}
function Gui($duong, $o) {
    Mo $duong | Out-Null
    $csrf = [regex]::Match($script:Than, 'name="csrfmiddlewaretoken" value="([^"]+)"').Groups[1].Value
    $ts = @("--data-urlencode", "csrfmiddlewaretoken=$csrf"); foreach ($k in $o.Keys) { $ts += @("--data-urlencode", "$k=$($o[$k])") }
    return (Mo $duong $ts)
}
function Hoi-Csdl($cau) {
    $kn = (Get-Content -Encoding UTF8 C:\KhoHSTL\ung_dung\cau_hinh.json -Raw | ConvertFrom-Json).KhoHstl.KET_NOI -replace 'Trust ?Server ?Certificate=\w+;?', ''
    $c = New-Object Data.SqlClient.SqlConnection $kn; $c.Open()
    try { $l = $c.CreateCommand(); $l.CommandText = $cau; return $l.ExecuteScalar() } finally { $c.Close() }
}

$kq = Gui "/tai-khoan/dang-nhap/" @{ username = "quantri"; password = "1" }
Dat ($kq -like "*doi-mat-khau*") "Đăng nhập quantri / 1 thì phải đổi mật khẩu ($kq)"
$kq = Gui "/tai-khoan/doi-mat-khau/" @{ old_password = "1"; new_password1 = "Kho-Thu-Nghiem-2026"; new_password2 = "Kho-Thu-Nghiem-2026" }
Dat ($kq -eq "200 $L/") "Đổi mật khẩu xong vào Tổng quan ($kq)"
foreach ($d in "/ho-so/", "/kho/", "/kho/hop/", "/danh-muc/", "/nhat-ky/", "/tai-khoan/nguoi-dung/", "/huong-dan/") { $kq = Mo $d; Dat ($kq -like "200 $L$d*") "Mở $d ($kq)" }
$kq = Mo "/tai-khoan/nguoi-dung/?q=quant"; Dat ($script:Than -match "/tai-khoan/nguoi-dung/\d+/") "Tìm người dùng theo một phần tên (quant)"
Mo "/" | Out-Null
$css = [regex]::Match($script:Than, 'href="(/static/css/app\.css[^"]*)"').Groups[1].Value
Dat ((Mo $css) -like "200*") "Tệp giao diện $css"
# Mô hình giọng nói: nạp được và trả lời (âm thanh máy tạo, không phải tiếng người, nên không xét chữ nhận ra).
Mo "/" | Out-Null
if (Test-Path "$Goi\giong") {
    Dat ($script:Than -match 'data-nghe="1"') "Có nút micro"
    $csrf = [regex]::Match($script:Than, 'data-csrf="([^"]+)"').Groups[1].Value
    $am = New-Object byte[] 64000; for ($i = 0; $i -lt 32000; $i++) { $m = [BitConverter]::GetBytes([int16](6000 * [math]::Sin($i / 12))); $am[2 * $i] = $m[0]; $am[2 * $i + 1] = $m[1] }
    [IO.File]::WriteAllBytes("$env:TEMP\am.pcm", $am)
    $kq = Mo "/tro-ly/nghe/" @("-H", "X-CSRFToken: $csrf", "-H", "Content-Type: application/octet-stream", "--data-binary", "@$env:TEMP\am.pcm")
    Dat ($kq -like "200*" -and $script:Than -match '"cau"') "Bộ nhận giọng nói chạy được ($kq $($script:Than))"
}

$ma = & curl.exe -s --ssl-no-revoke --max-time 20 -o NUL -w "%{http_code}" "$L/tai-khoan/dang-nhap/"
Dat ($ma -eq "200") "Chứng chỉ HTTPS được máy tin ($ma)"

# Tài khoản chạy web không sửa được nhật ký, không tạo được bảng.
$quyen = Hoi-Csdl "EXECUTE AS USER = 'IIS APPPOOL\KhoHSTL'; SELECT CONCAT(HAS_PERMS_BY_NAME('dbo.nhat_ky_nhatkyhethong','OBJECT','INSERT'), HAS_PERMS_BY_NAME('dbo.nhat_ky_nhatkyhethong','OBJECT','UPDATE'), HAS_PERMS_BY_NAME('dbo.nhat_ky_nhatkyhethong','OBJECT','DELETE'), HAS_PERMS_BY_NAME(NULL,'DATABASE','CREATE TABLE'), HAS_PERMS_BY_NAME(NULL,NULL,'CONTROL SERVER')); REVERT"
Dat ($quyen -eq "10000") "Quyền tối thiểu của tài khoản web ($quyen)"

New-Item -ItemType Directory -Force C:\KhoHSTL\du_lieu\tep\thu | Out-Null; Set-Content C:\KhoHSTL\du_lieu\tep\thu\a.txt "tep thu"
Start-ScheduledTask KhoHSTL-SaoLuu; Start-Sleep 5
for ($i = 0; $i -lt 60 -and (Get-ScheduledTask KhoHSTL-SaoLuu).State -eq "Running"; $i++) { Start-Sleep 2 }
$b = @(Get-ChildItem -Directory C:\KhoHSTL\sao_luu -Filter "20*")
Dat ($b.Count -eq 1 -and (Test-Path "$($b[0].FullName)\SHA256SUMS")) "Tác vụ sao lưu hằng ngày chạy được bằng SYSTEM"
$b1 = $b[0].FullName

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$Goi\CAI_DAT.ps1" -KhongHoi | Out-Host
Dat ($LASTEXITCODE -eq 0) "Cập nhật bằng gói KhoHSTL_CapNhat"
Dat ((Mo "/ho-so/") -like "200 $L/ho-so/*") "Sau cập nhật vẫn còn đăng nhập"
Dat (@(Get-ChildItem -Directory C:\KhoHSTL\sao_luu -Filter "20*").Count -eq 2) "Cập nhật có sao lưu trước"

# Phục hồi về bản trước khi có thêm một đơn vị.
$truoc = Hoi-Csdl "SELECT COUNT(*) FROM dbo.to_chuc_donvi"
Hoi-Csdl "INSERT dbo.to_chuc_donvi (ma, ten, loai, thu_tu, con_hieu_luc, ngay_tao, ngay_cap_nhat) VALUES ('THU','Thu','PHONG',0,1,SYSUTCDATETIME(),SYSUTCDATETIME())" | Out-Null
Remove-Item C:\KhoHSTL\du_lieu\tep\thu\a.txt
powershell.exe -NoProfile -ExecutionPolicy Bypass -File C:\KhoHSTL\PHUC_HOI.ps1 -Nguon $b1 -KhongHoi | Out-Host
Dat ($LASTEXITCODE -eq 0) "Phục hồi"
Dat ((Hoi-Csdl "SELECT COUNT(*) FROM dbo.to_chuc_donvi") -eq $truoc) "Dữ liệu về đúng lúc sao lưu"
Dat (Test-Path C:\KhoHSTL\du_lieu\tep\thu\a.txt) "Tệp đính kèm đã mất được trả lại"
Dat ((Mo "/tai-khoan/dang-nhap/") -like "200*") "Web chạy với CSDL vừa phục hồi"
$kq = Gui "/tai-khoan/dang-nhap/" @{ username = "quantri"; password = "Kho-Thu-Nghiem-2026" }
Dat ((Mo "/ho-so/") -like "200 $L/ho-so/*") "Đăng nhập lại được sau phục hồi"

& "$Lay\ung_dung\KhoHstl.exe" xuat-du-lieu-cu --nguon "Host=127.0.0.1;Port=1;Username=a;Password=b" --ra "$env:TEMP\x.zip" | Out-Host
Dat ($LASTEXITCODE -eq 1) "Chương trình lấy dữ liệu cũ chạy được không cần cài .NET (báo lỗi kết nối gọn gàng)"
& $Exe kiem-tra-nhat-ky; Dat ($LASTEXITCODE -eq 0) "Nhật ký toàn vẹn"
# Chuyển nhà trọn vẹn: máy cũ (PostgreSQL có sẵn trên máy GitHub, dữ liệu bịa) -> LAY_DU_LIEU_CU -> CÀI MỚI kèm tệp dữ liệu.
$pg = $env:PGBIN; $env:PGUSER = "postgres"; $env:PGPASSWORD = "root"
Get-Service "postgresql*" | Set-Service -StartupType Manual -PassThru | Start-Service
for ($i = 0; $i -lt 30; $i++) { & "$pg\pg_isready.exe" -h 127.0.0.1 -q; if ($LASTEXITCODE -eq 0) { break }; Start-Sleep 1 }
& "$pg\createdb.exe" -h 127.0.0.1 -T template0 -E UTF8 ban_cu; Dat ($LASTEXITCODE -eq 0) "Dựng máy cũ giả"
& "$pg\psql.exe" -h 127.0.0.1 -q -v ON_ERROR_STOP=1 -d ban_cu -f "$PSScriptRoot\ban_cu_gia.sql" | Out-Null; Dat ($LASTEXITCODE -eq 0) "Nạp dữ liệu bịa vào máy cũ giả"
$cu = "$env:TEMP\ban cu"; New-Item -ItemType Directory -Force "$cu\media\thu" | Out-Null
[IO.File]::WriteAllText("$cu\media\thu\Quyết định.pdf", "tep bia")
[IO.File]::WriteAllLines("$cu\.env", [string[]]@("DB_NAME=ban_cu", "DB_USER=postgres", "DB_PASSWORD=root", "DB_HOST=127.0.0.1", "DB_PORT=5432", "MEDIA_ROOT=$cu\media"))
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$Lay\LAY_DU_LIEU_CU.ps1" -DuAn $cu -KhongHoi | Out-Host
Dat ($LASTEXITCODE -eq 0) "Lấy dữ liệu từ máy cũ"
$goiCu = @(Get-ChildItem $Lay -Filter "du_lieu_cu*.zip")[0].FullName
Import-Module WebAdministration
Stop-Website KhoHSTL; Remove-Item C:\KhoHSTL\ung_dung\cau_hinh.json
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$Goi\CAI_DAT.ps1" -DuLieu $goiCu -KhongHoi | Out-Host
Dat ($LASTEXITCODE -eq 0) "Cài mới kèm dữ liệu bản cũ"
Remove-Item $goiCu
Dat ((Hoi-Csdl "SELECT COUNT(*) FROM dbo.ho_so_hoso") -eq 200) "Đủ 200 hồ sơ"
Dat (Test-Path "C:\KhoHSTL\du_lieu\tep\thu\Quyết định.pdf") "Tệp đính kèm sang đủ"
Remove-Item $Banh
$kq = Gui "/tai-khoan/dang-nhap/" @{ username = "nv002"; password = "1" }
Dat ($kq -like "*doi-mat-khau*") "Tài khoản bản cũ đăng nhập bằng mật khẩu tạm 1, phải đổi ($kq)"
$kq = Gui "/tai-khoan/doi-mat-khau/" @{ old_password = "1"; new_password1 = "Kho-Thu-Nghiem-2026"; new_password2 = "Kho-Thu-Nghiem-2026" }
$kq = Mo "/ho-so/?q=chung+tu"
Dat ($kq -like "200*" -and ($script:Than -replace "</?mark[^>]*>", "") -match "Chứng từ kế toán ngày") "Tìm không dấu ra hồ sơ của bản cũ ($kq)"
$csrf = [regex]::Match($script:Than, 'data-csrf="([^"]+)"').Groups[1].Value
[IO.File]::WriteAllText("$env:TEMP\cau.json", '{"cau": "co bao nhieu ho so"}')
$kq = Mo "/tro-ly/hoi/" @("-H", "X-CSRFToken: $csrf", "-H", "Content-Type: application/json", "--data-binary", "@$env:TEMP\cau.json")
Dat ($kq -like "200*" -and $script:Than -match "200") "Trợ lý trả lời ($kq)"
foreach ($d in "/ho-so/gay/?id=1&tai=1", "/kho/hop/gay/?id=1&tai=1", "/kho/so-ra-vao/?in=1&word=1") { $kq = Mo $d; Dat ($kq -like "200*" -and $script:Than.StartsWith("PK")) "Tệp Word $d" }
& $Exe xuat-kiem-ke --ra "$env:TEMP\kk" | Out-Host; Dat (@(Get-ChildItem "$env:TEMP\kk" -Filter "kiem-ke-*.json").Count -eq 2) "Lấy dữ liệu kiểm kê cho hai kho"
& $Exe kiem-tra-nhat-ky; Dat ($LASTEXITCODE -eq 0) "Nhật ký của bản cũ vẫn toàn vẹn sau khi chuyển"
exit 0
