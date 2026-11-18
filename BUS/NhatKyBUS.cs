using System.Collections.Generic;
using System.Threading.Tasks;
using DAL;
using DTO;

namespace BUS
{
    public interface INhatKyBUS
    {
        Task GhiNhatKyAsync(int nguoiDungId, string hanhDong, string? chiTiet = null);
        Task<List<NhatKyHeThong>> LayDanhSachNhatKyAsync(int top = 100);
    }

    public class NhatKyBUS : INhatKyBUS
    {
        private readonly DanhMucDAL _danhMucDAL;

        public NhatKyBUS(DanhMucDAL danhMucDAL)
        {
            _danhMucDAL = danhMucDAL;
        }

        public async Task GhiNhatKyAsync(int nguoiDungId, string hanhDong, string? chiTiet = null)
        {
            await _danhMucDAL.GhiNhatKyAsync(nguoiDungId, hanhDong, chiTiet);
        }

        public async Task<List<NhatKyHeThong>> LayDanhSachNhatKyAsync(int top = 100)
        {
            return await _danhMucDAL.LayDanhSachNhatKyAsync(top);
        }
    }
}
