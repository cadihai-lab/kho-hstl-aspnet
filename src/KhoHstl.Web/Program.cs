using KhoHstl.Lenh;
using KhoHstl.Web;

if (args.Length > 0 && !args[0].StartsWith('-')) return LenhQuanTri.Chay(args);
UngDung.Tao(args).Run();
return 0;
