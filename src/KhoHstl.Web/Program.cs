using KhoHstl.Lenh;
using KhoHstl.Web;

// IIS (chạy trong w3wp) đưa cả tên tệp ".\KhoHstl.dll" vào tham số đầu tiên.
if (args.Length > 0 && args[0].EndsWith("KhoHstl.dll", StringComparison.OrdinalIgnoreCase)) args = args[1..];
if (args.Length > 0 && !args[0].StartsWith('-')) return LenhQuanTri.Chay(args);
UngDung.Tao(args).Run();
return 0;
