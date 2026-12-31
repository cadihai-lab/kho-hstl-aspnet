using System.Collections.Concurrent;
using System.Text;

namespace KhoHstl.NenTang;

/// <summary>Đổi qua lại giữa tên kiểu cột CSDL (ho_so_so) và tên C# (HoSoSo).</summary>
public static class TenGoi
{
    private static readonly ConcurrentDictionary<string, string> BoNho = new();

    public static string SangCot(string ten) => BoNho.GetOrAdd(ten, static t =>
    {
        var s = new StringBuilder();
        for (var i = 0; i < t.Length; i++)
        {
            if (char.IsUpper(t[i]) && i > 0) s.Append('_');
            s.Append(char.ToLowerInvariant(t[i]));
        }
        return s.ToString();
    });

    public static string SangCSharp(string ten)
    {
        var s = new StringBuilder();
        foreach (var p in ten.Split('_', StringSplitOptions.RemoveEmptyEntries)) s.Append(char.ToUpperInvariant(p[0])).Append(p, 1, p.Length - 1);
        return s.ToString();
    }
}
