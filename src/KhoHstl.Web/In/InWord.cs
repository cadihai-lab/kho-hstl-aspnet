using System.Net;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using static KhoHstl.In.TepWord;

namespace KhoHstl.In;

/// <summary>
/// Đổi một mẫu in (HTML đã điền dữ liệu) thành tệp Word sửa được (người dùng yêu cầu 30/12/2026). Đổi từ chính trang in nên nội dung hai bản luôn như
/// nhau; ở đây chỉ hiểu các lớp trình bày mà các mẫu trong thư mục Mau dùng: phần đầu hai cột, bảng, hàng chữ ký, bìa, nhãn.
/// </summary>
public static partial class InWord
{
    private enum Canh { Trai, Giua, Phai }
    private sealed record Dang(double Pt = 12, bool Dam = false, bool Nghieng = false, bool Gach = false, bool Hoa = false, Canh Canh = Canh.Trai, double Truoc = 0, double Sau = 0, double Thut = 0);

    [GeneratedRegex(@"^(ho_so|khai_thac|xet_huy)/in_m\d+\.html$|^(kiem_ke|dieu_chuyen)/bien_ban\.html$|^kho/so_m\d+_in\.html$|^kho/nhan_(m08|tang_qr)\.html$|^ho_so/nhan_qr\.html$")] private static partial Regex MauIn();
    [GeneratedRegex(@"<title>(.*?)</title>", RegexOptions.Singleline)] private static partial Regex TheTieuDe();
    [GeneratedRegex(@"[ \t\r\n]+")] private static partial Regex Trang();

    public static bool LaMauIn(string mau) => MauIn().IsMatch(mau);
    public static string TieuDe(string html) => WebUtility.HtmlDecode(TheTieuDe().Match(html).Groups[1].Value).Trim();

    /// <summary>Thêm nút tải tệp Word vào khung chỉ dẫn ở đầu trang in (khung này không in ra).</summary>
    public static string ThemNut(string html, string url)
    {
        const string khung = "<div class=\"huong-dan\">";
        var vt = html.IndexOf(khung, StringComparison.Ordinal);
        return vt < 0 ? html : html.Insert(vt + khung.Length, "<!--moi--><a href=\"" + WebUtility.HtmlEncode(url + (url.Contains('?') ? "&" : "?") + "word=1")
            + "\" style=\"display:inline-block;margin:0 10px 6px 0;padding:6px 14px;background:#AE1C3F;color:#fff;border-radius:4px;text-decoration:none;font-weight:bold\">Tải tệp Word để sửa</a><!--/moi-->");
    }

    public static byte[] Doi(string html)
    {
        var goc = Nut.Doc(html);
        var tep = new TepWord(TieuDe(html));
        var than = goc.Tim(n => n.Ten == "body").First();
        var (ngang, nhan) = (html.Contains("size: A4 landscape"), than.The.Any(n => n.Co("trang")));
        var (leDoc, leNgang) = nhan ? (than.Tim(n => n.Co("so-gia-tri")).Any() ? 10d : 8d, 8d) : (15d, 12d);
        new Dung(tep).Khoi(tep.Than, than.Con, new(), Twip((ngang ? 297 : 210) - 2 * leNgang));
        if (tep.Than.LastChild is not Paragraph) tep.Than.Append(DoanMong());
        return tep.Xong(ngang, leDoc, leNgang);
    }

    private sealed class Dung(TepWord tep)
    {
        /// <summary>Thẻ này tự xuống dòng (khối) hay nằm trong dòng, và chữ bên trong trình bày thế nào.</summary>
        private static (bool Khoi, Dang D) Xem(Nut n, Dang d)
        {
            var cha = n.Cha!;
            var khoi = n.Ten is "p" or "div" or "h1" or "ul" or "li" || n.Kieu("display") == "block";
            if (khoi) d = d with { Truoc = 0, Sau = 0 };
            switch (n.Ten)
            {
                case "b" or "strong": d = d with { Dam = true }; break;
                case "i": d = d with { Nghieng = true }; break;
                case "u": d = d with { Gach = true }; break;
                case "h1": d = d with { Dam = true, Hoa = true, Pt = 14, Canh = Canh.Giua, Truoc = n.TrongLop("tren") || n.TrongLop("khung") ? 0 : 20, Sau = 6 }; break;
                case "p": d = d with { Truoc = 5, Sau = 5 }; break;
                case "li": d = d with { Thut = 18, Sau = 2 }; break;
            }
            if (cha.Co("dv") && n.Ten is "span" or "b" && cha.Co("dv") || cha.Cha?.Co("dau") == true && n.Ten == "b" || cha.Cha?.Co("bang-ky") == true && n.Ten == "b" || cha.Co("gc") && n.Ten == "i")
                (khoi, d) = (true, d with { Truoc = 0, Sau = 0 });
            if ((cha.Cha?.Co("bang-ky") == true || cha.Cha?.Co("ky") == true) && n.Ten == "i") (khoi, d) = (true, d with { Pt = 10, Truoc = 0, Sau = 62 }); // 22 mm để ký
            if (n.Co("trai")) d = d with { Hoa = true };
            if (n.Co("ten-phong") || n.Co("ten-dv") && ReferenceEquals(cha.The.Last(), n)) d = d with { Gach = true };
            if (n.Co("dv")) d = d with { Canh = Canh.Giua };
            if (n.Co("dia-danh")) d = d with { Canh = Canh.Phai, Nghieng = true, Truoc = 6 };
            if (n.Co("phu")) d = d with { Canh = Canh.Giua, Sau = 11 };
            if (n.Co("giua")) d = d with { Canh = Canh.Giua };
            if (n.Co("dong")) d = d with { Truoc = 5.5, Sau = 5.5 };
            if (n.Co("dien-tu")) d = d with { Pt = 9 };
            if (n.Co("gc")) d = d with { Pt = 11, Truoc = 11 };
            if (n.Co("hs")) d = d with { Pt = 34, Dam = true, Canh = Canh.Giua, Truoc = 80, Sau = 6 };
            if (n.Co("ngay-mo")) d = d with { Pt = 16, Dam = true, Canh = Canh.Giua };
            if (n.Co("tieu-de") && n.TrongLop("bia")) d = d with { Pt = 13, Truoc = 28 };
            if (n.Co("qr")) d = d with { Canh = Canh.Giua, Pt = 8 };
            // Nhãn hộp M08
            if (n.Co("tieu-de") && n.TrongLop("nhan")) d = d with { Pt = 11, Dam = true, Hoa = true, Canh = Canh.Giua, Truoc = 14 };
            if (n.Co("so")) d = d with { Pt = 13, Dam = true, Canh = Canh.Giua, Truoc = 20 };
            if (n.Co("so-gia-tri")) d = d with { Pt = 22, Dam = true, Canh = Canh.Giua, Truoc = 5, Sau = 8 };
            if (n.Co("tu-den")) d = d with { Pt = 11, Dam = true, Truoc = 14, Canh = Canh.Trai };
            // Nhãn 62 x 30 mm
            if (n.Co("kho") || n.Co("ten")) d = d with { Pt = 7.5, Hoa = n.Co("kho") };
            if (n.Co("ma")) d = d with { Pt = n.Cha!.Co("chu") && n.Cha.The.Any(x => x.Co("tt")) ? 7.2 : 12.5, Dam = true, Canh = Canh.Trai };
            if (n.Co("td") || n.Co("tt")) d = d with { Pt = 6 };
            if (n.Co("dv") && n.TrongLop("nhan")) d = d with { Pt = 5.8, Hoa = true, Canh = Canh.Trai };
            d = n.Kieu("text-align") switch { "right" => d with { Canh = Canh.Phai }, "center" => d with { Canh = Canh.Giua }, "left" => d with { Canh = Canh.Trai }, _ => d };
            if (n.KieuPt("margin-top") is { } tren) d = d with { Truoc = tren };
            if (n.KieuPt("font-size") is { } co) d = d with { Pt = co };
            return (khoi, d);
        }

        private static JustificationValues Doi(Canh c) => c switch { Canh.Giua => JustificationValues.Center, Canh.Phai => JustificationValues.Right, _ => JustificationValues.Left };

        private Paragraph? _doan;
        private bool _dauDong;

        public void Khoi(OpenXmlCompositeElement vao, IEnumerable<Nut> con, Dang d, int rong)
        {
            void Ngat() => _doan = null;
            void Noi(Run r, Dang k)
            {
                if (_doan is null)
                {
                    var p = CachDoan(Doi(d.Canh), d.Truoc, d.Sau);
                    if (d.Thut > 0) p.InsertBefore(new Indentation { Left = TwipPt(d.Thut).ToString(), Hanging = TwipPt(d.Thut / 2).ToString() }, p.Justification);
                    vao.Append(_doan = new Paragraph(p));
                    _dauDong = true;
                    if (d.Thut > 0) _doan.Append(Chu("- ", k.Pt));
                }
                _doan.Append(r);
            }
            void Di(Nut n, Dang k)
            {
                if (n.LaChu)
                {
                    var s = Trang().Replace(n.Chu, " ");
                    if (_doan is null || _dauDong) s = s.TrimStart(' ');
                    if (s == "") return;
                    Noi(Chu(s, k.Pt, k.Dam, k.Nghieng, k.Gach, k.Hoa), k);
                    _dauDong = false;
                    return;
                }
                if (n.Ten == "br") { Noi(new Run(new Break()), k); _dauDong = true; return; }
                if (n.Ten == "svg") { Noi(tep.Qr(n.ThuocTinh["data-ma"], n.TrongLop("bia") ? 24 : n.TrongLop("so") || n.Cha!.Ten == "td" ? 16 : n.Cha!.Co("qr") ? 28 : 23), k); _dauDong = false; return; }
                if (n.Co("huong-dan") || n.Ten is "style" or "script" or "title" || n.Kieu("clear") is not null) return;
                if (Rieng(vao, n, k, rong)) { Ngat(); return; }
                var (khoi, moi) = Xem(n, k);
                if (!khoi) { foreach (var c in n.Con) Di(c, moi); return; }
                Ngat();
                Khoi(vao, n.Con, moi, rong);
                Ngat();
            }
            Ngat();
            foreach (var n in con) Di(n, d);
            Ngat();
        }

        /// <summary>Các khối có bố cục riêng: phần đầu hai cột, hàng chữ ký, bìa, bảng, tờ nhãn.</summary>
        private bool Rieng(OpenXmlCompositeElement vao, Nut n, Dang d, int rong)
        {
            if (n.Ten == "table") { TachBang(vao); BangKe(vao, n, d with { Pt = 11 }, rong); return true; }
            if (n.Co("mau")) { TachBang(vao); KhungMau(vao, n, rong); return true; }
            if (n.Co("dau")) { TachBang(vao); Cot(vao, [n.The], [rong * 45 / 100, rong - rong * 45 / 100], d with { Pt = 11, Canh = Canh.Giua }); return true; }
            if (n.Co("tren"))
            {
                foreach (var m in n.The.Where(x => x.Co("mau"))) { TachBang(vao); KhungMau(vao, m, rong); }
                TachBang(vao);
                Cot(vao, [n.The.Where(x => !x.Co("mau"))], [rong * 45 / 100, rong - rong * 45 / 100], d);
                return true;
            }
            if (n.Co("bang-ky"))
            {
                Dem(vao, 23);
                var hang = new List<List<Nut>>();
                foreach (var x in n.The) if (hang.Count > 0 && hang[^1].Count == 1 && !hang[^1][0].Co("ca-hang") && !x.Co("ca-hang")) hang[^1].Add(x); else hang.Add([x]);
                Cot(vao, hang, [rong / 2, rong - rong / 2], d with { Canh = Canh.Giua });
                return true;
            }
            if (n.Co("ky"))
            {
                Dem(vao, n.KieuPt("margin-top") ?? 23);
                var o = n.The.ToList();
                if (n.Kieu("justify-content") == "flex-end") o.Insert(0, new() { Ten = "div", Cha = n });
                Cot(vao, [o], [.. Enumerable.Range(0, o.Count).Select(i => rong / o.Count)], d with { Canh = Canh.Giua });
                return true;
            }
            if (n.Co("duoi")) { TachBang(vao); Cot(vao, [n.The], [.. Enumerable.Repeat(rong / n.The.Count(), n.The.Count())], d); return true; }
            if (n.Co("bia") || n.Co("khung")) { TachBang(vao); Khung(vao, n, d, rong); return true; }
            if (n.Co("trang")) { ToNhan(vao, n, d); return true; }
            return false;
        }

        private static void TachBang(OpenXmlCompositeElement vao) { if (vao.LastChild is Table) vao.Append(DoanMong()); }
        private static void Dem(OpenXmlCompositeElement vao, double pt) => vao.Append(new Paragraph(new ParagraphProperties(new KeepNext(), new SpacingBetweenLines { Before = "0", After = "0", Line = TwipPt(pt).ToString(), LineRule = LineSpacingRuleValues.Exact })));

        private void TrongO(TableCell o, IEnumerable<Nut> con, Dang d, int rong)
        {
            Khoi(o, con, d, rong);
            if (o.LastChild is not Paragraph) o.Append(o.LastChild is Table ? DoanMong() : new Paragraph(CachDoan(Doi(d.Canh))));
        }

        private void KhungMau(OpenXmlCompositeElement vao, Nut n, int rong)
        {
            var w = Twip(34);
            var b = Bang([w], true);
            b.GetFirstChild<TableProperties>()!.InsertAfter(new TableJustification { Val = TableRowAlignmentValues.Right }, b.GetFirstChild<TableProperties>()!.TableWidth);
            var o = O(w);
            o.Append(new Paragraph(CachDoan(JustificationValues.Center, 1, 1), Chu(Trang().Replace(n.ToanChu, " ").Trim(), 11)));
            b.Append(new TableRow(o));
            vao.Append(b, DoanMong());
        }

        /// <summary>Các ô cạnh nhau, không kẻ. Hàng ít ô hơn số cột thì ô cuối trải hết hàng.</summary>
        private void Cot(OpenXmlCompositeElement vao, IEnumerable<IEnumerable<Nut>> hang, int[] cot, Dang d)
        {
            var b = Bang(cot, false);
            foreach (var h in hang)
            {
                var (dong, o) = (Dong(), h.ToList());
                for (var i = 0; i < o.Count; i++)
                {
                    var gop = i == o.Count - 1 ? cot.Length - i : 1;
                    var w = cot.Skip(i).Take(gop).Sum();
                    var x = O(w, gop, doc: o[i].Cha!.Co("duoi") ? TableVerticalAlignmentValues.Bottom : null);
                    var (_, k) = Xem(o[i], d);
                    TrongO(x, o[i].Ten == "h1" ? [o[i]] : o[i].Con, k with { Truoc = 0, Sau = 0 }, w - 120);
                    dong.Append(x);
                }
                b.Append(dong);
            }
            vao.Append(b);
        }

        /// <summary>Khung bìa hồ sơ (viền đôi, cao gần hết trang, phần phông số ở đáy) hoặc khung viền đơn.</summary>
        private void Khung(OpenXmlCompositeElement vao, Nut n, Dang d, int rong)
        {
            var bia = n.Co("bia");
            var b = Bang([rong], false, Twip(12));
            EnumValue<BorderValues> k = bia ? BorderValues.Double : BorderValues.Single;
            b.GetFirstChild<TableProperties>()!.TableBorders = new(new TopBorder { Val = k, Size = 6 }, new LeftBorder { Val = k, Size = 6 }, new BottomBorder { Val = k, Size = 6 }, new RightBorder { Val = k, Size = 6 });
            var duoi = n.The.Where(x => x.Co("duoi")).ToList();
            foreach (var (con, cao) in new[] { (n.Con.Except(duoi).ToList(), bia ? 190 : 10), (duoi, 40) })
            {
                if (con.Count == 0) continue;
                var o = O(rong, doc: ReferenceEquals(con, duoi) ? TableVerticalAlignmentValues.Bottom : null);
                Dem(o, 14);
                TrongO(o, con, d, rong - 2 * Twip(12));
                var dong = Dong(caoMm: cao);
                dong.Append(o);
                b.Append(dong);
            }
            vao.Append(b);
        }

        // ---------------- Bảng kẻ ----------------

        private void BangKe(OpenXmlCompositeElement vao, Nut bang, Dang d, int rong)
        {
            var dong = bang.Tim(n => n.Ten == "tr").ToList();
            // Đặt từng ô vào lưới; ô gộp dọc chiếm chỗ ở các dòng dưới.
            var luoi = new List<List<(int Cot, int Gop, Nut? O, bool GopDoc)>>();
            var cho = new Dictionary<int, (int Con, int Gop)>();
            foreach (var tr in dong)
            {
                var (hang, c) = (new List<(int, int, Nut?, bool)>(), 0);
                void LapCho() { while (cho.TryGetValue(c, out var x) && x.Con > 0) { hang.Add((c, x.Gop, null, true)); cho[c] = (x.Con - 1, x.Gop); c += x.Gop; } }
                foreach (var o in tr.The)
                {
                    LapCho();
                    var (gop, doc) = (o.So("colspan"), o.So("rowspan"));
                    hang.Add((c, gop, o, doc > 1));
                    if (doc > 1) cho[c] = (doc - 1, gop);
                    c += gop;
                }
                LapCho();
                luoi.Add(hang);
            }
            var cot = ChiaCot(luoi, luoi.Max(h => h.Sum(x => x.Gop)), rong);
            var b = Bang(cot, true);
            for (var i = 0; i < dong.Count; i++)
            {
                var dau = dong[i].Cha!.Ten == "thead";
                var r = Dong(dau);
                foreach (var (c, gop, o, doc) in luoi[i])
                {
                    var w = cot.Skip(c).Take(gop).Sum();
                    var x = O(w, gop, doc ? o is null ? MergedCellValues.Continue : MergedCellValues.Restart : null, doc: dau ? TableVerticalAlignmentValues.Center : null);
                    if (o is null) x.Append(new Paragraph());
                    else TrongO(x, o.Con, Xem(o, d).D with { Dam = o.Ten == "th", Canh = o.Ten == "th" || o.Co("giua") || o.Co("qr") ? Canh.Giua : Canh.Trai, Pt = o.Co("dien-tu") ? 9 : 11, Truoc = 0, Sau = 0 }, w - 120);
                    r.Append(x);
                }
                b.Append(r);
            }
            vao.Append(b);
        }

        /// <summary>Chia bề rộng theo nội dung: mỗi cột đủ cho từ dài nhất, phần còn lại chia theo lượng chữ.</summary>
        private static int[] ChiaCot(List<List<(int Cot, int Gop, Nut? O, bool GopDoc)>> luoi, int so, int rong)
        {
            const double kyTu = 118; // bề rộng trung bình một ký tự cỡ 11, tính bằng 1/20 điểm
            var (hep, muon) = (new double[so], new double[so]);
            foreach (var h in luoi)
                foreach (var (c, gop, o, _) in h)
                {
                    if (o is null || gop > 1) continue;
                    var chu = Trang().Replace(o.ToanChu, " ").Trim();
                    var qr = o.Tim(x => x.Ten == "svg").Any();
                    hep[c] = Math.Max(hep[c], qr ? Twip(17) : Math.Min(24, chu.Split(' ', '/', '-').Max(t => t.Length)) * kyTu * (o.Ten == "th" ? 1.12 : 1));
                    muon[c] = Math.Max(muon[c], Math.Min(chu.Length, o.Ten == "th" ? 14 : 120) * kyTu);
                }
            var min = hep.Select(x => Math.Max(x + 140, 400)).ToArray();
            var tyLe = Math.Min(1, rong / min.Sum());
            var them = min.Select((m, i) => Math.Max(0, muon[i] + 140 - m)).ToArray();
            var con = Math.Max(0, rong - min.Sum());
            var tong = them.Sum();
            var ra = min.Select((m, i) => (int)(m * tyLe + (tong > 0 ? con * them[i] / tong : con / so))).ToArray();
            ra[^1] += rong - ra.Sum();
            return ra;
        }

        // ---------------- Tờ nhãn ----------------

        private void ToNhan(OpenXmlCompositeElement vao, Nut trang, Dang d)
        {
            var nhan = trang.The.ToList();
            var m08 = nhan.Exists(n => n.Tim(x => x.Co("so-gia-tri")).Any());
            var (r, c, ho, motHang) = m08 ? (90, 120, 6, 2) : (62, 30, 3, 3);
            var hangs = nhan.Chunk(motHang).ToList();
            for (var i = 0; i < hangs.Count; i++)
            {
                TachBang(vao);
                var o = hangs[i];
                var b = Bang(Enumerable.Range(0, o.Length * 2 - 1).Select(j => Twip(j % 2 == 0 ? r : ho)), false, Twip(m08 ? 5 : 1));
                var dong = Dong(caoMm: c, dungCao: true);
                for (var j = 0; j < o.Length; j++)
                {
                    if (j > 0) { var trong = O(Twip(ho)); trong.Append(new Paragraph()); dong.Append(trong); }
                    var x = O(Twip(r), vien: Vien(m08 ? BorderValues.Double : BorderValues.Single, 4), doc: m08 ? null : TableVerticalAlignmentValues.Center);
                    if (m08) TrongO(x, o[j].Con, d, Twip(r - 10));
                    else
                    {
                        var qr = o[j].The.First(n => n.Ten == "svg");
                        var trongNhan = Bang([Twip(25), Twip(r - 28)], false, 20);
                        var (a, ch) = (O(Twip(25), doc: TableVerticalAlignmentValues.Center), O(Twip(r - 28), doc: TableVerticalAlignmentValues.Center));
                        a.Append(new Paragraph(CachDoan(JustificationValues.Center), tep.Qr(qr.ThuocTinh["data-ma"], 23.5)));
                        TrongO(ch, o[j].The.Where(n => n.Co("chu")).SelectMany(n => n.Con), d, Twip(r - 28));
                        trongNhan.Append(new TableRow(a, ch));
                        x.Append(trongNhan, DoanMong());
                    }
                    dong.Append(x);
                }
                b.Append(dong);
                vao.Append(b);
                if (i < hangs.Count - 1) Dem(vao, ho / 25.4 * 72);
            }
        }
    }

    internal static TableCellBorders Vien(BorderValues k, uint co, bool tren = true, bool duoi = true)
    {
        var v = new TableCellBorders();
        if (tren) v.Append(new TopBorder { Val = k, Size = co });
        v.Append(new LeftBorder { Val = k, Size = co });
        if (duoi) v.Append(new BottomBorder { Val = k, Size = co });
        v.Append(new RightBorder { Val = k, Size = co });
        return v;
    }
}
