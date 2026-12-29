namespace QuanLyVLXD.Data
{
    // Sinh mã tiếp theo theo tiền tố, ví dụ: NSP001, NSP002... hoặc KH001, KH002...
    public static class MaTuDong
    {
        public static string Tiep(IEnumerable<string> maDaCo, string tienTo, int soChuSo = 3)
        {
            int lonNhat = 0;
            foreach (var ma in maDaCo)
            {
                if (ma.StartsWith(tienTo) && int.TryParse(ma.Substring(tienTo.Length), out int so) && so > lonNhat)
                {
                    lonNhat = so;
                }
            }
            return tienTo + (lonNhat + 1).ToString().PadLeft(soChuSo, '0');
        }
    }
}
