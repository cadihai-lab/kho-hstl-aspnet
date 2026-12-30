namespace KhoHstl.NenTang;

/// <summary>Danh sách (mã, nhãn) của một trường có lựa chọn.</summary>
public sealed class LuaChon(params (string Ma, string Nhan)[] ds) : List<(string Ma, string Nhan)>(ds)
{
    public bool Co(string? ma) => ma is not null && Exists(x => x.Ma == ma);

    /// <summary>Nhãn của mã; mã không có trong danh sách thì trả về chính mã đó.</summary>
    public string Nhan(string? ma)
    {
        foreach (var x in this) if (x.Ma == ma) return x.Nhan;
        return ma ?? "";
    }
}
