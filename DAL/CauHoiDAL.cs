using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using DTO;
using MySqlConnector;

namespace DAL
{
    public class CauHoiDAL
    {
        private void PopulateBaseInfo(CauHoi c, DataRow row)
        {
            c.Id = DatabaseHelper.GetValue<int>(row, "Id");
            c.NoiDung = DatabaseHelper.GetValue<string>(row, "NoiDung") ?? string.Empty;
            c.HinhAnh = DatabaseHelper.GetValue<string>(row, "HinhAnh");
            c.LoaiCauHoi = DatabaseHelper.GetValue<string>(row, "LoaiCauHoi") ?? string.Empty;
            c.MucDo = DatabaseHelper.GetValue<string>(row, "MucDo") ?? "De";
            c.TrangThai = DatabaseHelper.GetValue<string>(row, "TrangThai") ?? "Nhap";
            c.LyDoMoKhoa = DatabaseHelper.GetValue<string>(row, "LyDoMoKhoa");
            c.NgayTao = DatabaseHelper.GetValue<DateTime>(row, "NgayTao");
            c.NgayCapNhat = DatabaseHelper.GetValue<DateTime?>(row, "NgayCapNhat");
            c.ChuongId = DatabaseHelper.GetValue<int>(row, "ChuongId");
            c.NguoiTaoId = DatabaseHelper.GetValue<int>(row, "NguoiTaoId");

            if (row.Table.Columns.Contains("TenChuong") && !row.IsNull("TenChuong"))
            {
                c.Chuong = new Chuong
                {
                    Id = c.ChuongId,
                    TenChuong = DatabaseHelper.GetValue<string>(row, "TenChuong") ?? string.Empty,
                    MonHocId = DatabaseHelper.GetValue<int>(row, "MonHocId")
                };

                if (row.Table.Columns.Contains("TenMonHoc") && !row.IsNull("TenMonHoc"))
                {
                    c.Chuong.MonHoc = new MonHoc
                    {
                        Id = c.Chuong.MonHocId,
                        TenMonHoc = DatabaseHelper.GetValue<string>(row, "TenMonHoc") ?? string.Empty,
                        MaMonHoc = DatabaseHelper.GetValue<string>(row, "MaMonHoc") ?? string.Empty
                    };
                }
            }

            if (row.Table.Columns.Contains("HoTenNguoiTao") && !row.IsNull("HoTenNguoiTao"))
            {
                c.NguoiTao = new NguoiDung
                {
                    Id = c.NguoiTaoId,
                    HoTen = DatabaseHelper.GetValue<string>(row, "HoTenNguoiTao") ?? string.Empty,
                    TenDangNhap = DatabaseHelper.GetValue<string>(row, "TenDangNhapNguoiTao") ?? string.Empty
                };
            }
        }

        public async Task<List<CauHoiTracNghiem>> LayDanhSachTracNghiemAsync(int? monHocId = null, int? chuongId = null)
        {
            var pList = new List<MySqlParameter>();
            string sql = @"
                SELECT c.*, ch.TenChuong, ch.MonHocId, m.TenMonHoc, m.MaMonHoc, 
                       u.HoTen AS HoTenNguoiTao, u.TenDangNhap AS TenDangNhapNguoiTao
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                JOIN MonHoc m ON ch.MonHocId = m.Id
                JOIN NguoiDung u ON c.NguoiTaoId = u.Id
                WHERE c.LoaiCauHoi = 'TracNghiem' ";

            if (monHocId.HasValue && monHocId.Value > 0)
            {
                sql += " AND m.Id = @MonHocId ";
                pList.Add(new MySqlParameter("@MonHocId", monHocId.Value));
            }
            if (chuongId.HasValue && chuongId.Value > 0)
            {
                sql += " AND ch.Id = @ChuongId ";
                pList.Add(new MySqlParameter("@ChuongId", chuongId.Value));
            }
            sql += " ORDER BY c.Id DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, pList.ToArray());
            var list = new List<CauHoiTracNghiem>();
            if (dt.Rows.Count == 0) return list;

            var idList = new List<int>();
            foreach (DataRow r in dt.Rows)
            {
                var tn = new CauHoiTracNghiem();
                PopulateBaseInfo(tn, r);
                list.Add(tn);
                idList.Add(tn.Id);
            }

            // Lấy danh sách đáp án trắc nghiệm
            if (idList.Count > 0)
            {
                string idsStr = string.Join(",", idList);
                string sqlAns = $"SELECT * FROM DapAnTracNghiem WHERE CauHoiId IN ({idsStr}) ORDER BY ThuTuMacDinh, Id";
                var dtAns = await DatabaseHelper.ExecuteDataTableAsync(sqlAns);
                var dict = new Dictionary<int, List<DapAnTracNghiem>>();
                foreach (DataRow r in dtAns.Rows)
                {
                    int chId = DatabaseHelper.GetValue<int>(r, "CauHoiId");
                    if (!dict.ContainsKey(chId)) dict[chId] = new List<DapAnTracNghiem>();
                    dict[chId].Add(new DapAnTracNghiem
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "Id"),
                        CauHoiId = chId,
                        NoiDungDapAn = DatabaseHelper.GetValue<string>(r, "NoiDungDapAn") ?? string.Empty,
                        LaDapAnDung = DatabaseHelper.GetValue<bool>(r, "LaDapAnDung"),
                        ThuTuMacDinh = DatabaseHelper.GetValue<int>(r, "ThuTuMacDinh")
                    });
                }

                foreach (var q in list)
                {
                    if (dict.TryGetValue(q.Id, out var ansList))
                    {
                        q.DapAnTracNghiems = ansList;
                    }
                }
            }

            return list;
        }

        public async Task<List<CauHoiTuLuan>> LayDanhSachTuLuanAsync(int? monHocId = null, int? chuongId = null)
        {
            var pList = new List<MySqlParameter>();
            string sql = @"
                SELECT c.*, ch.TenChuong, ch.MonHocId, m.TenMonHoc, m.MaMonHoc, 
                       u.HoTen AS HoTenNguoiTao, u.TenDangNhap AS TenDangNhapNguoiTao,
                       d.HuongDanCham, d.ThangDiemChiTiet, d.DiemMacDinh, d.SoDongGoiY
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                JOIN MonHoc m ON ch.MonHocId = m.Id
                JOIN NguoiDung u ON c.NguoiTaoId = u.Id
                LEFT JOIN DapAnTuLuan d ON c.Id = d.CauHoiId
                WHERE c.LoaiCauHoi = 'TuLuan' ";

            if (monHocId.HasValue && monHocId.Value > 0)
            {
                sql += " AND m.Id = @MonHocId ";
                pList.Add(new MySqlParameter("@MonHocId", monHocId.Value));
            }
            if (chuongId.HasValue && chuongId.Value > 0)
            {
                sql += " AND ch.Id = @ChuongId ";
                pList.Add(new MySqlParameter("@ChuongId", chuongId.Value));
            }
            sql += " ORDER BY c.Id DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, pList.ToArray());
            var list = new List<CauHoiTuLuan>();
            foreach (DataRow r in dt.Rows)
            {
                var tl = new CauHoiTuLuan();
                PopulateBaseInfo(tl, r);

                if (dt.Columns.Contains("HuongDanCham") && !r.IsNull("HuongDanCham"))
                {
                    tl.DapAnTuLuan = new DapAnTuLuan
                    {
                        CauHoiId = tl.Id,
                        HuongDanCham = DatabaseHelper.GetValue<string>(r, "HuongDanCham") ?? string.Empty,
                        ThangDiemChiTiet = DatabaseHelper.GetValue<string>(r, "ThangDiemChiTiet"),
                        DiemMacDinh = DatabaseHelper.GetValue<decimal>(r, "DiemMacDinh"),
                        SoDongGoiY = DatabaseHelper.GetValue<int>(r, "SoDongGoiY")
                    };
                }

                list.Add(tl);
            }

            return list;
        }

        public async Task<CauHoi?> LayTheoIdAsync(int id)
        {
            string sql = @"
                SELECT c.*, ch.TenChuong, ch.MonHocId, m.TenMonHoc, m.MaMonHoc, 
                       u.HoTen AS HoTenNguoiTao, u.TenDangNhap AS TenDangNhapNguoiTao
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                JOIN MonHoc m ON ch.MonHocId = m.Id
                JOIN NguoiDung u ON c.NguoiTaoId = u.Id
                WHERE c.Id = @Id LIMIT 1";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@Id", id));
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            string loai = DatabaseHelper.GetValue<string>(row, "LoaiCauHoi") ?? "TracNghiem";

            if (loai == "TracNghiem")
            {
                var tn = new CauHoiTracNghiem();
                PopulateBaseInfo(tn, row);

                string sqlAns = "SELECT * FROM DapAnTracNghiem WHERE CauHoiId = @CauHoiId ORDER BY ThuTuMacDinh, Id";
                var dtAns = await DatabaseHelper.ExecuteDataTableAsync(sqlAns, new MySqlParameter("@CauHoiId", id));
                foreach (DataRow r in dtAns.Rows)
                {
                    tn.DapAnTracNghiems.Add(new DapAnTracNghiem
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "Id"),
                        CauHoiId = id,
                        NoiDungDapAn = DatabaseHelper.GetValue<string>(r, "NoiDungDapAn") ?? string.Empty,
                        LaDapAnDung = DatabaseHelper.GetValue<bool>(r, "LaDapAnDung"),
                        ThuTuMacDinh = DatabaseHelper.GetValue<int>(r, "ThuTuMacDinh")
                    });
                }
                return tn;
            }
            else
            {
                var tl = new CauHoiTuLuan();
                PopulateBaseInfo(tl, row);

                string sqlAns = "SELECT * FROM DapAnTuLuan WHERE CauHoiId = @CauHoiId LIMIT 1";
                var dtAns = await DatabaseHelper.ExecuteDataTableAsync(sqlAns, new MySqlParameter("@CauHoiId", id));
                if (dtAns.Rows.Count > 0)
                {
                    var r = dtAns.Rows[0];
                    tl.DapAnTuLuan = new DapAnTuLuan
                    {
                        CauHoiId = id,
                        HuongDanCham = DatabaseHelper.GetValue<string>(r, "HuongDanCham") ?? string.Empty,
                        ThangDiemChiTiet = DatabaseHelper.GetValue<string>(r, "ThangDiemChiTiet"),
                        DiemMacDinh = DatabaseHelper.GetValue<decimal>(r, "DiemMacDinh"),
                        SoDongGoiY = DatabaseHelper.GetValue<int>(r, "SoDongGoiY")
                    };
                }
                return tl;
            }
        }

        public async Task<int> ThemTracNghiemAsync(CauHoiTracNghiem ch, List<DapAnTracNghiem> dapAns)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sqlCh = @"
                    INSERT INTO CauHoi (NoiDung, HinhAnh, LoaiCauHoi, MucDo, TrangThai, LyDoMoKhoa, NgayTao, NgayCapNhat, ChuongId, NguoiTaoId)
                    VALUES (@NoiDung, @HinhAnh, 'TracNghiem', @MucDo, @TrangThai, @LyDoMoKhoa, @NgayTao, @NgayCapNhat, @ChuongId, @NguoiTaoId);
                    SELECT LAST_INSERT_ID();";

                var obj = await DatabaseHelper.ExecuteScalarAsync(sqlCh, conn, trans,
                    new MySqlParameter("@NoiDung", ch.NoiDung),
                    new MySqlParameter("@HinhAnh", DatabaseHelper.ToDbVal(ch.HinhAnh)),
                    new MySqlParameter("@MucDo", ch.MucDo),
                    new MySqlParameter("@TrangThai", ch.TrangThai),
                    new MySqlParameter("@LyDoMoKhoa", DatabaseHelper.ToDbVal(ch.LyDoMoKhoa)),
                    new MySqlParameter("@NgayTao", ch.NgayTao),
                    new MySqlParameter("@NgayCapNhat", DatabaseHelper.ToDbVal(ch.NgayCapNhat)),
                    new MySqlParameter("@ChuongId", ch.ChuongId),
                    new MySqlParameter("@NguoiTaoId", ch.NguoiTaoId));

                int newId = Convert.ToInt32(obj);

                foreach (var da in dapAns)
                {
                    string sqlDa = @"
                        INSERT INTO DapAnTracNghiem (CauHoiId, NoiDungDapAn, LaDapAnDung, ThuTuMacDinh)
                        VALUES (@CauHoiId, @NoiDungDapAn, @LaDapAnDung, @ThuTuMacDinh);";
                    await DatabaseHelper.ExecuteNonQueryAsync(sqlDa, conn, trans,
                        new MySqlParameter("@CauHoiId", newId),
                        new MySqlParameter("@NoiDungDapAn", da.NoiDungDapAn),
                        new MySqlParameter("@LaDapAnDung", da.LaDapAnDung),
                        new MySqlParameter("@ThuTuMacDinh", da.ThuTuMacDinh));
                }

                await trans.CommitAsync();
                return newId;
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task<int> ThemTuLuanAsync(CauHoiTuLuan ch, DapAnTuLuan dapAn)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sqlCh = @"
                    INSERT INTO CauHoi (NoiDung, HinhAnh, LoaiCauHoi, MucDo, TrangThai, LyDoMoKhoa, NgayTao, NgayCapNhat, ChuongId, NguoiTaoId)
                    VALUES (@NoiDung, @HinhAnh, 'TuLuan', @MucDo, @TrangThai, @LyDoMoKhoa, @NgayTao, @NgayCapNhat, @ChuongId, @NguoiTaoId);
                    SELECT LAST_INSERT_ID();";

                var obj = await DatabaseHelper.ExecuteScalarAsync(sqlCh, conn, trans,
                    new MySqlParameter("@NoiDung", ch.NoiDung),
                    new MySqlParameter("@HinhAnh", DatabaseHelper.ToDbVal(ch.HinhAnh)),
                    new MySqlParameter("@MucDo", ch.MucDo),
                    new MySqlParameter("@TrangThai", ch.TrangThai),
                    new MySqlParameter("@LyDoMoKhoa", DatabaseHelper.ToDbVal(ch.LyDoMoKhoa)),
                    new MySqlParameter("@NgayTao", ch.NgayTao),
                    new MySqlParameter("@NgayCapNhat", DatabaseHelper.ToDbVal(ch.NgayCapNhat)),
                    new MySqlParameter("@ChuongId", ch.ChuongId),
                    new MySqlParameter("@NguoiTaoId", ch.NguoiTaoId));

                int newId = Convert.ToInt32(obj);

                string sqlDa = @"
                    INSERT INTO DapAnTuLuan (CauHoiId, HuongDanCham, ThangDiemChiTiet, DiemMacDinh, SoDongGoiY)
                    VALUES (@CauHoiId, @HuongDanCham, @ThangDiemChiTiet, @DiemMacDinh, @SoDongGoiY);";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlDa, conn, trans,
                    new MySqlParameter("@CauHoiId", newId),
                    new MySqlParameter("@HuongDanCham", dapAn.HuongDanCham),
                    new MySqlParameter("@ThangDiemChiTiet", DatabaseHelper.ToDbVal(dapAn.ThangDiemChiTiet)),
                    new MySqlParameter("@DiemMacDinh", dapAn.DiemMacDinh),
                    new MySqlParameter("@SoDongGoiY", dapAn.SoDongGoiY));

                await trans.CommitAsync();
                return newId;
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task CapNhatTracNghiemAsync(int id, int chuongId, string mucDo, string noiDung, List<DapAnTracNghiem> dsDapAn)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sqlCh = @"UPDATE CauHoi 
                                 SET ChuongId = @ChuongId, MucDo = @MucDo, NoiDung = @NoiDung, NgayCapNhat = @NgayCapNhat 
                                 WHERE Id = @Id";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlCh, conn, trans,
                    new MySqlParameter("@ChuongId", chuongId),
                    new MySqlParameter("@MucDo", mucDo),
                    new MySqlParameter("@NoiDung", noiDung),
                    new MySqlParameter("@NgayCapNhat", DateTime.Now),
                    new MySqlParameter("@Id", id));

                // Xóa đáp án cũ
                string sqlDel = "DELETE FROM DapAnTracNghiem WHERE CauHoiId = @CauHoiId";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlDel, conn, trans, new MySqlParameter("@CauHoiId", id));

                // Thêm đáp án mới
                foreach (var da in dsDapAn)
                {
                    string sqlDa = @"INSERT INTO DapAnTracNghiem (CauHoiId, NoiDungDapAn, LaDapAnDung, ThuTuMacDinh) 
                                     VALUES (@CauHoiId, @NoiDungDapAn, @LaDapAnDung, @ThuTuMacDinh)";
                    await DatabaseHelper.ExecuteNonQueryAsync(sqlDa, conn, trans,
                        new MySqlParameter("@CauHoiId", id),
                        new MySqlParameter("@NoiDungDapAn", da.NoiDungDapAn),
                        new MySqlParameter("@LaDapAnDung", da.LaDapAnDung),
                        new MySqlParameter("@ThuTuMacDinh", da.ThuTuMacDinh));
                }

                await trans.CommitAsync();
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task CapNhatTuLuanAsync(int id, int chuongId, string mucDo, string noiDung, string huongDanCham, string? thangDiem, decimal diemMacDinh, int soDong)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                string sqlCh = @"UPDATE CauHoi 
                                 SET ChuongId = @ChuongId, MucDo = @MucDo, NoiDung = @NoiDung, NgayCapNhat = @NgayCapNhat 
                                 WHERE Id = @Id";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlCh, conn, trans,
                    new MySqlParameter("@ChuongId", chuongId),
                    new MySqlParameter("@MucDo", mucDo),
                    new MySqlParameter("@NoiDung", noiDung),
                    new MySqlParameter("@NgayCapNhat", DateTime.Now),
                    new MySqlParameter("@Id", id));

                string sqlDa = @"UPDATE DapAnTuLuan 
                                 SET HuongDanCham = @HuongDanCham, ThangDiemChiTiet = @ThangDiemChiTiet, DiemMacDinh = @DiemMacDinh, SoDongGoiY = @SoDongGoiY 
                                 WHERE CauHoiId = @CauHoiId";
                await DatabaseHelper.ExecuteNonQueryAsync(sqlDa, conn, trans,
                    new MySqlParameter("@HuongDanCham", huongDanCham),
                    new MySqlParameter("@ThangDiemChiTiet", DatabaseHelper.ToDbVal(thangDiem)),
                    new MySqlParameter("@DiemMacDinh", diemMacDinh),
                    new MySqlParameter("@SoDongGoiY", soDong),
                    new MySqlParameter("@CauHoiId", id));

                await trans.CommitAsync();
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task CapNhatTrangThaiAsync(int id, string trangThai, string? lyDoMoKhoa = null)
        {
            string sql = "UPDATE CauHoi SET TrangThai = @TrangThai, LyDoMoKhoa = @LyDoMoKhoa, NgayCapNhat = @NgayCapNhat WHERE Id = @Id";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@TrangThai", trangThai),
                new MySqlParameter("@LyDoMoKhoa", DatabaseHelper.ToDbVal(lyDoMoKhoa)),
                new MySqlParameter("@NgayCapNhat", DateTime.Now),
                new MySqlParameter("@Id", id));
        }

        public async Task<bool> KiemTraCauHoiDaSuDungAsync(int cauHoiId)
        {
            string sql = "SELECT COUNT(*) FROM ChiTietDeThiGoc WHERE CauHoiId = @CauHoiId";
            var obj = await DatabaseHelper.ExecuteScalarAsync(sql, new MySqlParameter("@CauHoiId", cauHoiId));
            return Convert.ToInt64(obj ?? 0) > 0;
        }

        public async Task XoaCauHoiAsync(int id)
        {
            await using var conn = DatabaseHelper.GetConnection();
            await conn.OpenAsync();
            await using var trans = await conn.BeginTransactionAsync();
            try
            {
                await DatabaseHelper.ExecuteNonQueryAsync("DELETE FROM DapAnTracNghiem WHERE CauHoiId = @Id", conn, trans, new MySqlParameter("@Id", id));
                await DatabaseHelper.ExecuteNonQueryAsync("DELETE FROM DapAnTuLuan WHERE CauHoiId = @Id", conn, trans, new MySqlParameter("@Id", id));
                await DatabaseHelper.ExecuteNonQueryAsync("DELETE FROM LichSuKiemDuyet WHERE LoaiDoiTuong = 'CauHoi' AND DoiTuongId = @Id", conn, trans, new MySqlParameter("@Id", id));
                await DatabaseHelper.ExecuteNonQueryAsync("DELETE FROM CauHoi WHERE Id = @Id", conn, trans, new MySqlParameter("@Id", id));
                await trans.CommitAsync();
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task ThemLichSuDuyetAsync(LichSuKiemDuyet ls)
        {
            string sql = @"INSERT INTO LichSuKiemDuyet (LoaiDoiTuong, DoiTuongId, KetQua, GhiChu, ThoiGian, NguoiDuyetId)
                           VALUES (@LoaiDoiTuong, @DoiTuongId, @KetQua, @GhiChu, @ThoiGian, @NguoiDuyetId)";
            await DatabaseHelper.ExecuteNonQueryAsync(sql,
                new MySqlParameter("@LoaiDoiTuong", ls.LoaiDoiTuong),
                new MySqlParameter("@DoiTuongId", ls.DoiTuongId),
                new MySqlParameter("@KetQua", ls.KetQua),
                new MySqlParameter("@GhiChu", DatabaseHelper.ToDbVal(ls.GhiChu)),
                new MySqlParameter("@ThoiGian", ls.ThoiGian),
                new MySqlParameter("@NguoiDuyetId", ls.NguoiDuyetId));
        }

        public async Task<List<LichSuKiemDuyet>> LayLichSuDuyetAsync(string loaiDoiTuong, int doiTuongId)
        {
            string sql = @"
                SELECT ls.*, u.HoTen AS HoTenNguoiDuyet, u.TenDangNhap 
                FROM LichSuKiemDuyet ls 
                JOIN NguoiDung u ON ls.NguoiDuyetId = u.Id 
                WHERE ls.LoaiDoiTuong = @LoaiDoiTuong AND ls.DoiTuongId = @DoiTuongId 
                ORDER BY ls.ThoiGian DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@LoaiDoiTuong", loaiDoiTuong),
                new MySqlParameter("@DoiTuongId", doiTuongId));

            var list = new List<LichSuKiemDuyet>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new LichSuKiemDuyet
                {
                    Id = DatabaseHelper.GetValue<int>(r, "Id"),
                    LoaiDoiTuong = DatabaseHelper.GetValue<string>(r, "LoaiDoiTuong") ?? string.Empty,
                    DoiTuongId = DatabaseHelper.GetValue<int>(r, "DoiTuongId"),
                    KetQua = DatabaseHelper.GetValue<string>(r, "KetQua") ?? string.Empty,
                    GhiChu = DatabaseHelper.GetValue<string>(r, "GhiChu"),
                    ThoiGian = DatabaseHelper.GetValue<DateTime>(r, "ThoiGian"),
                    NguoiDuyetId = DatabaseHelper.GetValue<int>(r, "NguoiDuyetId"),
                    NguoiDuyet = new NguoiDung
                    {
                        Id = DatabaseHelper.GetValue<int>(r, "NguoiDuyetId"),
                        HoTen = DatabaseHelper.GetValue<string>(r, "HoTenNguoiDuyet") ?? string.Empty,
                        TenDangNhap = DatabaseHelper.GetValue<string>(r, "TenDangNhap") ?? string.Empty
                    }
                });
            }
            return list;
        }

        public async Task<List<CauHoi>> LayDanhSachCauHoiTheoDieuKienAsync(int chuongId, string loaiCauHoi, string mucDo, string trangThai = "DaDuyet")
        {
            string sql = @"SELECT * FROM CauHoi 
                           WHERE ChuongId = @ChuongId AND LoaiCauHoi = @LoaiCauHoi AND MucDo = @MucDo AND TrangThai = @TrangThai";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql,
                new MySqlParameter("@ChuongId", chuongId),
                new MySqlParameter("@LoaiCauHoi", loaiCauHoi),
                new MySqlParameter("@MucDo", mucDo),
                new MySqlParameter("@TrangThai", trangThai));

            var list = new List<CauHoi>();
            foreach (DataRow r in dt.Rows)
            {
                if (loaiCauHoi == "TracNghiem")
                {
                    var tn = new CauHoiTracNghiem();
                    PopulateBaseInfo(tn, r);
                    list.Add(tn);
                }
                else
                {
                    var tl = new CauHoiTuLuan();
                    PopulateBaseInfo(tl, r);
                    list.Add(tl);
                }
            }
            return list;
        }
    
        public async Task<Dictionary<string, int>> LayThongKeSoLuongCauHoiDaDuyetAsync(int monHocId)
        {
            string sql = @"
                SELECT c.ChuongId, c.LoaiCauHoi, c.MucDo, COUNT(*) AS SoLuong
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                WHERE ch.MonHocId = @MonHocId AND c.TrangThai = 'DaDuyet'
                GROUP BY c.ChuongId, c.LoaiCauHoi, c.MucDo";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@MonHocId", monHocId));
            var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow r in dt.Rows)
            {
                int chuongId = DatabaseHelper.GetValue<int>(r, "ChuongId");
                string loai = DatabaseHelper.GetValue<string>(r, "LoaiCauHoi") ?? "";
                string mucDo = DatabaseHelper.GetValue<string>(r, "MucDo") ?? "";
                int count = Convert.ToInt32(r["SoLuong"]);

                string key = $"{chuongId}_{loai}_{mucDo}";
                dict[key] = count;
            }

            return dict;
        }

        public async Task<Dictionary<int, string>> LayLichSuTuChoiMoiNhatMapAsync(string loaiDoiTuong, List<int> doiTuongIds)
        {
            var map = new Dictionary<int, string>();
            if (doiTuongIds == null || doiTuongIds.Count == 0) return map;

            string idsStr = string.Join(",", doiTuongIds.Distinct());
            string sql = $@"
                SELECT ls.DoiTuongId, ls.GhiChu
                FROM LichSuKiemDuyet ls
                WHERE ls.LoaiDoiTuong = @LoaiDoiTuong
                  AND ls.KetQua = 'KhongDat'
                  AND ls.DoiTuongId IN ({idsStr})
                ORDER BY ls.ThoiGian DESC, ls.Id DESC";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@LoaiDoiTuong", loaiDoiTuong));
            foreach (DataRow r in dt.Rows)
            {
                int id = DatabaseHelper.GetValue<int>(r, "DoiTuongId");
                string? ghiChu = DatabaseHelper.GetValue<string>(r, "GhiChu");
                if (!map.ContainsKey(id) && !string.IsNullOrEmpty(ghiChu))
                {
                    map[id] = ghiChu;
                }
            }
            return map;
        }

        public async Task<List<int>> LayMonHocIdsDaSoanCuaNguoiDungAsync(int userId)
        {
            string sql = @"
                SELECT DISTINCT ch.MonHocId
                FROM CauHoi c
                JOIN Chuong ch ON c.ChuongId = ch.Id
                WHERE c.NguoiTaoId = @UserId";

            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql, new MySqlParameter("@UserId", userId));
            var list = new List<int>();
            foreach (DataRow r in dt.Rows)
            {
                list.Add(DatabaseHelper.GetValue<int>(r, "MonHocId"));
            }
            return list;
        }

        public async Task<HashSet<int>> LayCauHoiIdsDaSuDungAsync(List<int> cauHoiIds)
        {
            var set = new HashSet<int>();
            if (cauHoiIds == null || cauHoiIds.Count == 0) return set;

            string idsStr = string.Join(",", cauHoiIds.Distinct());
            string sql = $"SELECT DISTINCT CauHoiId FROM ChiTietDeThiGoc WHERE CauHoiId IN ({idsStr})";
            var dt = await DatabaseHelper.ExecuteDataTableAsync(sql);
            foreach (DataRow r in dt.Rows)
            {
                set.Add(DatabaseHelper.GetValue<int>(r, "CauHoiId"));
            }
            return set;
        }
    }
}
