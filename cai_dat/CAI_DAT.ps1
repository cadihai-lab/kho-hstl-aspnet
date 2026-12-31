<#
BỘ CÀI / BỘ CẬP NHẬT Kho HSTL (bản ASP.NET Core) cho máy chủ KHÔNG có Internet. Bấm đúp CAI_DAT.bat (tự xin quyền Administrator).
Gói do GitHub Actions đóng sẵn (.github/workflows/dong-goi.yml).

Tự nhận biết:
  - Máy chưa có <Goc>\ung_dung\cau_hinh.json -> CÀI MỚI: IIS, .NET 10 Hosting Bundle, SQL Server 2025 Express (bản cài riêng tên KHOHSTL, không đụng
    SQL Server có sẵn), chương trình, CSDL, HTTPS cổng 443, sao lưu hằng ngày.
    Có tệp du_lieu_cu*.zip cạnh tệp này (lấy từ máy cũ bằng LAY_DU_LIEU_CU.bat) thì nạp dữ liệu đó; không có thì tạo CSDL trống và tài khoản quản trị.
  - Máy đã cài -> CẬP NHẬT: sao lưu trước, thay chương trình, nâng cấp CSDL. Dữ liệu, tệp đính kèm, cấu hình giữ nguyên.
#>
param(
    [string]$Goc = "C:\KhoHSTL",
    [int]$Cong = 443,
    [string]$DuLieu = "",
    [switch]$KhongHoi
)
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$Goi = $PSScriptRoot
$Ten = "KhoHSTL"                       # tên site, application pool
$MayCsdl = "KHOHSTL"                   # tên bản cài SQL Server
$TkWeb = "IIS APPPOOL\$Ten"
$TkSql = "NT SERVICE\MSSQL`$$MayCsdl"
$TacVuSaoLuu = "KhoHSTL-SaoLuu"
$UngDung = Join-Path $Goc "ung_dung"; $DuLieuGoc = Join-Path $Goc "du_lieu"; $SaoLuu = Join-Path $Goc "sao_luu"
$TepCauHinh = Join-Path $UngDung "cau_hinh.json"
$Exe = Join-Path $UngDung "KhoHstl.exe"
$CanKhoiDongLai = $false

[Console]::OutputEncoding = [Text.Encoding]::UTF8
function Buoc($s) { Write-Host ""; Write-Host "== $(Get-Date -Format 'HH:mm:ss') $s" -ForegroundColor Cyan }
function Chay($exe, $thamSo) {
    # Chương trình ghi cảnh báo ra luồng lỗi thì Windows PowerShell coi là lỗi dừng nếu để "Stop": chỉ xét mã trả về.
    $cu = $ErrorActionPreference; $ErrorActionPreference = "Continue"
    & $exe @thamSo | Out-Host
    $ma = $LASTEXITCODE; $ErrorActionPreference = $cu
    if ($ma -ne 0) { throw "$(Split-Path -Leaf $exe) $($thamSo[0]) trả về mã lỗi $ma" }
}
function Cai($exe, $thamSo, $viec) {
    $p = Start-Process -Wait -PassThru -FilePath $exe -ArgumentList $thamSo
    if ($p.ExitCode -eq 3010 -or $p.ExitCode -eq 1641) { $script:CanKhoiDongLai = $true }
    elseif ($p.ExitCode -ne 0) { throw "$viec lỗi (mã $($p.ExitCode))" }
}
function Quyen($duong, $them) {
    # Chỉ Administrators, SYSTEM và các tài khoản kê thêm vào được.
    $ds = @("*S-1-5-32-544:(OI)(CI)F", "*S-1-5-18:(OI)(CI)F") + $them
    & icacls.exe $duong /inheritance:r /grant:r @ds | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Không đặt được quyền cho $duong" }
}
function Dung-Web {
    if (-not (Test-Path "IIS:\AppPools\$Ten")) { return }
    if ((Get-WebAppPoolState $Ten).Value -ne "Stopped") { Stop-WebAppPool $Ten }
    for ($i = 0; $i -lt 60; $i++) {
        if ((Get-WebAppPoolState $Ten).Value -eq "Stopped" -and -not (Get-ChildItem "IIS:\AppPools\$Ten\WorkerProcesses" -ErrorAction SilentlyContinue)) { Start-Sleep 1; return }
        Start-Sleep 1
    }
    throw "Không dừng được chương trình web sau 60 giây"
}
function Hoi-Cong { & curl.exe -sk -o NUL -w "%{http_code}" --max-time 60 "https://localhost:$Cong/tai-khoan/dang-nhap/" }

$ai = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $ai.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw "Cần chạy bằng quyền Administrator: bấm đúp CAI_DAT.bat." }

Buoc "Kiểm tra máy và gói cài"
$hdh = Get-CimInstance Win32_OperatingSystem
Write-Host "$($hdh.Caption) bản $($hdh.BuildNumber), RAM $([math]::Round($hdh.TotalVisibleMemorySize / 1MB, 1)) GB"
if ($env:PROCESSOR_ARCHITECTURE -ne "AMD64" -or (Get-CimInstance Win32_Processor | Select-Object -First 1).Architecture -ne 9) { throw "Cần máy dùng bộ xử lý Intel/AMD 64 bit: SQL Server không cài được trên máy ARM." }
if ([int]$hdh.BuildNumber -lt 17763) { throw "Cần Windows Server 2019 trở lên (hoặc Windows 10 bản 1809 trở lên để thử)." }
$LaServer = $hdh.ProductType -ne 1
foreach ($dong in Get-Content -Encoding UTF8 (Join-Path $Goi "SHA256SUMS")) {
    if (-not $dong.Trim()) { continue }
    $ma, $tepGoi = $dong -split '\s+\*?', 2
    $d = Join-Path $Goi $tepGoi
    if (-not (Test-Path -LiteralPath $d)) { throw "Thiếu tệp $tepGoi trong gói. Giải nén lại gói cài." }
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $d).Hash.ToLower() -ne $ma) { throw "Sai mã băm: $tepGoi. Chép lại gói." }
}
$PhienBan = Get-Content -Encoding UTF8 (Join-Path $Goi "PHIEN_BAN.txt")
Write-Host "Gói: $($PhienBan -join ' | ')"
$CaiMoi = -not (Test-Path $TepCauHinh)
if (-not $DuLieu) {
    $g = Get-ChildItem -File (Join-Path $Goi "du_lieu_cu*.zip") -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($g) { $DuLieu = $g.FullName }
}
if ($DuLieu -and -not (Test-Path -LiteralPath $DuLieu)) { throw "Không thấy tệp dữ liệu $DuLieu" }
if ($CaiMoi) {
    Write-Host "Chưa có $TepCauHinh -> CÀI MỚI vào $Goc" -ForegroundColor Yellow
    if ($DuLieu) { Write-Host "Sẽ nạp dữ liệu của bản cũ: $DuLieu" -ForegroundColor Yellow } else { Write-Host "Không có tệp du_lieu_cu*.zip: tạo kho trống" -ForegroundColor Yellow }
    $trong = (Get-PSDrive ($Goc.Substring(0, 1))).Free / 1GB
    if ($trong -lt 8) { throw "Ổ $($Goc.Substring(0, 2)) chỉ còn $([math]::Round($trong, 1)) GB, cần ít nhất 8 GB." }
    $dangGiu = Get-NetTCPConnection -LocalPort $Cong -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($dangGiu -and -not (Test-Path "$TepCauHinh.dang-cai")) { throw "Cổng $Cong đang được chương trình khác dùng ($((Get-Process -Id $dangGiu.OwningProcess -ErrorAction SilentlyContinue).ProcessName)). Mở PowerShell bằng quyền Administrator rồi chạy: .\CAI_DAT.ps1 -Cong 8443" }
} else { Write-Host "Đã có $TepCauHinh -> CẬP NHẬT (giữ nguyên dữ liệu)" -ForegroundColor Yellow }
if (-not $KhongHoi) { Read-Host "Nhấn Enter để bắt đầu (Ctrl+C để hủy)" | Out-Null }

# ---------- IIS ----------
Buoc "IIS"
if ($LaServer) {
    $kq = Install-WindowsFeature Web-Server, Web-AppInit, Web-Mgmt-Console
    if (-not $kq.Success) { throw "Không bật được IIS" }
    if ($kq.RestartNeeded -eq "Yes") { $CanKhoiDongLai = $true }
} else {
    $kq = Enable-WindowsOptionalFeature -Online -NoRestart -All -FeatureName IIS-WebServerRole, IIS-WebServer, IIS-StaticContent, IIS-DefaultDocument, IIS-HttpErrors, IIS-RequestFiltering, IIS-ApplicationInit, IIS-ManagementConsole, IIS-ManagementScriptingTools
    if ($kq.RestartNeeded) { $CanKhoiDongLai = $true }
}
Import-Module WebAdministration

# ---------- .NET ----------
Buoc ".NET 10 Hosting Bundle"
$bc = Get-ChildItem -File (Join-Path $Goi "bo_cai") -Filter "dotnet-hosting-10*-win.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
$co = @(Get-ChildItem -Directory "$env:ProgramFiles\dotnet\shared\Microsoft.AspNetCore.App" -Filter "10.0.*" -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^10\.0\.\d+$' } | ForEach-Object { [version]$_.Name } | Sort-Object -Descending)
$coAncm = Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll"
$banGoi = if ($bc -and $bc.Name -match '(10\.0\.\d+)') { [version]$Matches[1] } else { $null }
if ($co -and $coAncm -and (-not $banGoi -or $co[0] -ge $banGoi)) { Write-Host "Đã có .NET $($co[0])" }
else {
    if (-not $bc) { throw "Máy chưa có .NET 10 Hosting Bundle và gói không kèm bộ cài: dùng gói KhoHSTL_CaiDat." }
    Write-Host "Cài $($bc.Name) ..."
    if (-not $CaiMoi) { Dung-Web }
    Cai $bc.FullName @("/install", "/quiet", "/norestart", "OPT_NO_X86=1") "Cài .NET Hosting Bundle"
    # IIS chỉ nhận .NET mới sau khi khởi động lại dịch vụ.
    & net.exe stop was /y | Out-Null
    & net.exe start w3svc | Out-Null
}
if (-not (Test-Path "$env:ProgramFiles\IIS\Asp.Net Core Module\V2\aspnetcorev2.dll")) { throw "Đã cài Hosting Bundle nhưng IIS chưa có ASP.NET Core Module" }

# ---------- SQL Server ----------
Buoc "SQL Server 2025 Express (bản cài riêng $MayCsdl)"
$dichVu = "MSSQL`$$MayCsdl"
if (Get-Service $dichVu -ErrorAction SilentlyContinue) { Write-Host "Đã có dịch vụ $dichVu" }
else {
    $bc = Get-ChildItem -File (Join-Path $Goi "bo_cai") -Filter "SQLEXPR*x64*.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $bc) { throw "Máy chưa có CSDL $MayCsdl và gói không kèm bộ cài SQL Server: dùng gói KhoHSTL_CaiDat." }
    $tam = Join-Path $env:TEMP "khohstl_sql_$PID"
    Write-Host "Bung $($bc.Name) ..."
    Cai $bc.FullName @("/q", "/x:`"$tam`"") "Bung bộ cài SQL Server"
    Write-Host "Cài SQL Server (khoảng 5 đến 15 phút) ..."
    # Chỉ kết nối trong máy (tắt TCP), quản trị là nhóm Administrators của máy.
    Cai (Join-Path $tam "SETUP.EXE") @("/Q", "/IACCEPTSQLSERVERLICENSETERMS", "/ACTION=Install", "/FEATURES=SQLENGINE", "/INSTANCENAME=$MayCsdl", "/UPDATEENABLED=False",
        "/SQLSVCSTARTUPTYPE=Automatic", "/SQLSYSADMINACCOUNTS=`"BUILTIN\Administrators`"", "/SQLCOLLATION=SQL_Latin1_General_CP1_CI_AS", "/TCPENABLED=0", "/NPENABLED=0",
        "/BROWSERSVCSTARTUPTYPE=Disabled", "/SQLSVCINSTANTFILEINIT=True") "Cài SQL Server (xem C:\Program Files\Microsoft SQL Server\170\Setup Bootstrap\Log\Summary.txt)"
    Remove-Item -Recurse -Force $tam -ErrorAction SilentlyContinue
}
Set-Service $dichVu -StartupType Automatic
Start-Service $dichVu

# ---------- Sao lưu trước khi cập nhật ----------
if ($CaiMoi) { Dung-Web } # lần cài trước dở dang có thể đang chạy chương trình chưa có cấu hình
else {
    # Dừng trước rồi mới sao lưu: không có gì nhập vào giữa lúc sao lưu và lúc thay chương trình.
    Buoc "Dừng chương trình web"
    Dung-Web
    Buoc "Sao lưu trước khi cập nhật"
    try { Chay $Exe @("sao-luu") } catch { Start-WebAppPool $Ten; throw "Sao lưu không thành công nên chưa cập nhật gì, chương trình cũ đã chạy lại. $_" }
}

# ---------- Chép chương trình ----------
Buoc "Chép chương trình vào $UngDung"
foreach ($d in $Goc, $UngDung, $DuLieuGoc, $SaoLuu, "$DuLieuGoc\tep", "$DuLieuGoc\khoa", "$DuLieuGoc\giong") { New-Item -ItemType Directory -Force -Path $d | Out-Null }
# /MIR chỉ áp dụng cho thư mục chương trình; cấu hình của máy giữ lại. Dữ liệu nằm ở thư mục khác.
& robocopy.exe (Join-Path $Goi "ung_dung") $UngDung /MIR /NFL /NDL /NJH /NJS /NP /R:10 /W:2 /XF "cau_hinh.json" | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy lỗi (mã $LASTEXITCODE)" }
if (Test-Path (Join-Path $Goi "giong")) { & robocopy.exe (Join-Path $Goi "giong") "$DuLieuGoc\giong" /E /NFL /NDL /NJH /NJS /NP | Out-Null; if ($LASTEXITCODE -ge 8) { throw "robocopy lỗi (mã $LASTEXITCODE)" } }
$global:LASTEXITCODE = 0
foreach ($t in "PHIEN_BAN.txt", "SAO_LUU.bat", "LAY_DU_LIEU_KIEM_KE.bat", "PHUC_HOI.bat", "PHUC_HOI.ps1", "HUONG_DAN.txt") { Copy-Item (Join-Path $Goi $t) $Goc -Force }

if ($CaiMoi) {
    $cauHinh = [ordered]@{ KhoHstl = [ordered]@{
            KET_NOI = "Server=lpc:(local)\$MayCsdl;Database=KhoHSTL;Integrated Security=true;TrustServerCertificate=true"
            THU_MUC_TEP = "$DuLieuGoc\tep"; THU_MUC_KHOA = "$DuLieuGoc\khoa"; THU_MUC_GIONG = "$DuLieuGoc\giong\vosk-model-vn-0.4"
            SAO_LUU_DIR = $SaoLuu; SAO_LUU_DICH_2 = ""; SAO_LUU_GIU_NGAY = 60
            PHUT_HET_PHIEN = 30; SO_LAN_SAI_TOI_DA = 5; PHUT_KHOA_TAI_KHOAN = 15
        } }
    # Ghi tên tạm: chỉ khi cài xong mới thành cau_hinh.json, để lần cài dở dang chạy lại vẫn là CÀI MỚI.
    $TepTam = "$TepCauHinh.dang-cai"
    [IO.File]::WriteAllText($TepTam, ($cauHinh | ConvertTo-Json -Depth 4), (New-Object Text.UTF8Encoding($false)))
    $env:KhoHstl__KET_NOI = $cauHinh.KhoHstl.KET_NOI; $env:KhoHstl__THU_MUC_TEP = $cauHinh.KhoHstl.THU_MUC_TEP
}

# ---------- IIS: application pool ----------
if (-not (Test-Path "IIS:\AppPools\$Ten")) { New-WebAppPool $Ten | Out-Null; Stop-WebAppPool $Ten -ErrorAction SilentlyContinue }
$pool = "IIS:\AppPools\$Ten"
Set-ItemProperty $pool managedRuntimeVersion ""
Set-ItemProperty $pool startMode AlwaysRunning
Set-ItemProperty $pool processModel.idleTimeout ([TimeSpan]::Zero)
Set-ItemProperty $pool recycling.periodicRestart.time ([TimeSpan]::Zero)
Clear-ItemProperty $pool -Name recycling.periodicRestart.schedule
New-ItemProperty $pool -Name recycling.periodicRestart.schedule -Value @{ value = "03:00:00" } | Out-Null
Set-ItemProperty $pool queueLength 5000

Buoc "Quyền thư mục"
Quyen $Goc @()
Quyen $UngDung @("${TkWeb}:(OI)(CI)RX")
Quyen $DuLieuGoc @("${TkWeb}:(OI)(CI)M")
Quyen $SaoLuu @("${TkSql}:(OI)(CI)M")

# ---------- CSDL ----------
Buoc "Tạo / nâng cấp CSDL"
Chay $Exe @("nang-cap-csdl")
if ($DuLieu -and -not $CaiMoi) {
    Write-Host "Có tệp dữ liệu của bản cũ: $DuLieu" -ForegroundColor Yellow
    Write-Host "THAY TOÀN BỘ dữ liệu đang có bằng dữ liệu này? (vừa sao lưu xong ở trên, phục hồi lại được)"
    if (-not $KhongHoi -and (Read-Host "Gõ THAY rồi Enter để thay, Enter để bỏ qua") -ne "THAY") { $DuLieu = "" }
    if ($KhongHoi) { Write-Host "Chạy không hỏi: bỏ qua, giữ dữ liệu đang có."; $DuLieu = "" }
}
$TaoQuanTri = $false
if ($DuLieu) {
    Buoc "Nạp dữ liệu của bản cũ"
    # Lần cài trước có thể dở dang sau khi đã nạp: cài mới thì được nạp lại từ đầu.
    Chay $Exe @("chuyen-du-lieu", "--goi", $DuLieu, "--ghi-de")
} elseif ($CaiMoi) {
    Buoc "Tạo tài khoản quản trị"
    $env:KHO_HSTL_MAT_KHAU_QUAN_TRI = "1"
    & $Exe tao-quan-tri --ten-dang-nhap quantri --ho-ten "Quản trị hệ thống" --ma-don-vi 4700 --ten-don-vi "Agribank Chi nhánh Khánh Hòa" --neu-chua-co | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Không tạo được tài khoản quản trị" }
    Remove-Item Env:KHO_HSTL_MAT_KHAU_QUAN_TRI
    $TaoQuanTri = $true
}
Chay $Exe @("cap-quyen", "--tai-khoan", $TkWeb)
if ($CaiMoi) {
    Move-Item -Force $TepTam $TepCauHinh
    Remove-Item Env:KhoHstl__KET_NOI, Env:KhoHstl__THU_MUC_TEP
}

# ---------- HTTPS, site ----------
$TepChungChi = Join-Path $Goc "CHUNG_CHI_GOC_cai_vao_may_tram.cer"
$TenMay = $env:COMPUTERNAME.ToLower()
$fqdn = ([Net.Dns]::GetHostEntry("")).HostName.ToLower()
$ip = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.IPAddress -notlike "169.254.*" -and $_.IPAddress -ne "127.0.0.1" } | ForEach-Object IPAddress)
if (-not (Get-Website -Name $Ten)) {
    Buoc "Chứng chỉ HTTPS và site trên IIS (cổng $Cong)"
    $caTen = "CN=Kho HSTL ($TenMay)"
    $ca = Get-ChildItem Cert:\LocalMachine\My | Where-Object { $_.Subject -eq $caTen -and $_.NotAfter -gt (Get-Date).AddYears(1) } | Select-Object -First 1
    if (-not $ca) {
        $ca = New-SelfSignedCertificate -Subject $caTen -CertStoreLocation Cert:\LocalMachine\My -KeyUsage CertSign, CRLSign, DigitalSignature -KeyExportPolicy NonExportable `
            -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(15) -TextExtension @("2.5.29.19={critical}{text}ca=1&pathlength=0")
    }
    Export-Certificate -Cert $ca -FilePath $TepChungChi | Out-Null
    Import-Certificate -FilePath $TepChungChi -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
    $san = (@($TenMay, $fqdn, "localhost") | Select-Object -Unique | ForEach-Object { "DNS=$_" }) + (@("127.0.0.1") + $ip | ForEach-Object { "IPAddress=$_" })
    $cc = New-SelfSignedCertificate -Subject "CN=$TenMay" -Signer $ca -CertStoreLocation Cert:\LocalMachine\My -KeyExportPolicy NonExportable -KeyLength 2048 -HashAlgorithm SHA256 `
        -NotAfter (Get-Date).AddYears(10) -KeyUsage DigitalSignature, KeyEncipherment -TextExtension @("2.5.29.17={text}$($san -join '&')", "2.5.29.37={text}1.3.6.1.5.5.7.3.1")
    New-Website -Name $Ten -PhysicalPath $UngDung -ApplicationPool $Ten -Port $Cong -Ssl | Out-Null
    (Get-WebBinding -Name $Ten -Protocol https).AddSslCertificate($cc.Thumbprint, "My")
    Set-ItemProperty "IIS:\Sites\$Ten" applicationDefaults.preloadEnabled $true
    Set-WebConfigurationProperty -PSPath "MACHINE/WEBROOT/APPHOST" -Location $Ten -Filter "system.webServer/security/authentication/anonymousAuthentication" -Name userName -Value ""
    if (-not (Get-NetFirewallRule -DisplayName "Kho HSTL HTTPS $Cong" -ErrorAction SilentlyContinue)) {
        New-NetFirewallRule -DisplayName "Kho HSTL HTTPS $Cong" -Direction Inbound -Protocol TCP -LocalPort $Cong -Action Allow | Out-Null
    }
} else { $Cong = [int]((Get-WebBinding -Name $Ten -Protocol https | Select-Object -First 1).bindingInformation -split ':')[1] }

Buoc "Sao lưu tự động 17:30 hằng ngày"
$chuTk = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest
$caiDat = New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Hours 3) -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -Force -TaskName $TacVuSaoLuu -Principal $chuTk -Settings $caiDat -Trigger (New-ScheduledTaskTrigger -Daily -At "17:30") `
    -Action @((New-ScheduledTaskAction -Execute $Exe -Argument "sao-luu" -WorkingDirectory $UngDung), (New-ScheduledTaskAction -Execute $Exe -Argument "don-thuc-hanh" -WorkingDirectory $UngDung)) | Out-Null
if ($CaiMoi) { & powercfg.exe /change standby-timeout-ac 0 }

Buoc "Chạy chương trình"
Start-WebAppPool $Ten
if ((Get-Website -Name $Ten).State -ne "Started") { Start-Website -Name $Ten }
$ma = ""
for ($i = 0; $i -lt 20 -and $ma -ne "200"; $i++) { $ma = Hoi-Cong; if ($ma -ne "200") { Start-Sleep 3 } }
if ($ma -ne "200") {
    Get-WinEvent -FilterHashtable @{ LogName = "Application"; StartTime = (Get-Date).AddMinutes(-10) } -MaxEvents 20 -ErrorAction SilentlyContinue | Where-Object { $_.ProviderName -match "IIS|\.NET|ASP" } | ForEach-Object { Write-Host $_.Message }
    throw "Trang đăng nhập chưa mở được (mã $ma). Chụp màn hình này gửi lại."
}
Write-Host "Trang đăng nhập trả lời bình thường." -ForegroundColor Green

$duoi = if ($Cong -eq 443) { "" } else { ":$Cong" }
if ($CaiMoi) {
    $tom = @(
        "KHO HSTL - CÀI ĐẶT XONG $(Get-Date -Format 'dd/MM/yyyy HH:mm')",
        "Địa chỉ truy cập: $((@($TenMay) + $ip | ForEach-Object { "https://$_$duoi" }) -join '   ')",
        "Chứng chỉ cho máy trạm (cài một lần, hoặc nhờ CNTT đẩy bằng Group Policy): $TepChungChi",
        "Sao lưu: hằng ngày 17:30 vào $SaoLuu, giữ 60 ngày. NÊN đặt nơi thứ hai (ổ khác, ổ mạng) ở dòng SAO_LUU_DICH_2 trong $TepCauHinh")
    if ($TaoQuanTri) { $tom += "Tài khoản quản trị: quantri, mật khẩu tạm: 1. ĐĂNG NHẬP VÀ ĐỔI NGAY." }
    else { $tom += "Mọi tài khoản của bản cũ dùng mật khẩu tạm 1, phải đổi khi đăng nhập lần đầu. TÀI KHOẢN QUẢN TRỊ ĐỔI NGAY."; $tom += "Tệp $DuLieu chứa toàn bộ dữ liệu kho: xóa khi đã kiểm tra xong." }
    [IO.File]::WriteAllLines((Join-Path $Goc "KET_QUA_CAI_DAT.txt"), [string[]]$tom, (New-Object Text.UTF8Encoding($true)))
    Write-Host ""; $tom | ForEach-Object { Write-Host $_ -ForegroundColor Green }
} else { Write-Host ""; Write-Host "CẬP NHẬT XONG: $($PhienBan -join ' | ')" -ForegroundColor Green }
if ($CanKhoiDongLai) { Write-Host "Windows cần KHỞI ĐỘNG LẠI máy để hoàn tất. Chương trình tự chạy lại sau khi máy lên." -ForegroundColor Yellow }
if (-not $KhongHoi) { Start-Process "https://localhost$duoi" }
