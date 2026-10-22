using System.Collections.Generic;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Models.ViewModels
{
    public class HomeViewModel
    {
        public IEnumerable<DanhMuc> DanhMucs { get; set; }
        public IEnumerable<KhoaHoc> KhoaHocs { get; set; }

        // THÊM 2 DÒNG NÀY
        public IEnumerable<KhoaHoc> TopKhoaHocs { get; set; }
        public IEnumerable<KhoaHoc> NewKhoaHocs { get; set; }
    }
}   