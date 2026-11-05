using System.Collections.Generic;
using WebKhoaHoc.Models; // Sửa lại namespace nếu bạn dùng tên khác

namespace WebKhoaHoc.Models.ViewModels
{
    public class HomeViewModel
    {
        public IEnumerable<DanhMuc> DanhMucs { get; set; }
        public IEnumerable<KhoaHoc> KhoaHocs { get; set; }
        public IEnumerable<KhoaHoc> TopKhoaHocs { get; set; }
        public IEnumerable<KhoaHoc> NewKhoaHocs { get; set; }
    }
}