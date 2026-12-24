USE [WebKhoaHoc];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

-- Set to 1 to preview the seeded rows and roll back instead of saving them.
DECLARE @DryRun bit = 0;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @InstructorSeeds TABLE
    (
        Email nvarchar(100) NOT NULL PRIMARY KEY,
        HoTen nvarchar(100) NOT NULL,
        MoTa nvarchar(1000) NOT NULL,
        AnhDaiDien nvarchar(300) NOT NULL
    );

    -- Sample portraits from Unsplash; replace these URLs with licensed/local assets for production.
    INSERT INTO @InstructorSeeds (Email, HoTen, MoTa, AnhDaiDien)
    VALUES
        (
            N'demo.programming@example.com',
            N'Giảng viên Lập trình (Mẫu)',
            N'Hồ sơ giảng viên mẫu phụ trách kiến thức lập trình nền tảng. Các bài học có mục tiêu, nội dung trọng tâm, bài thực hành và tiêu chí tự đánh giá.',
            N'https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&w=500&q=80'
        ),
        (
            N'demo.frontend@example.com',
            N'Giảng viên Front-end (Mẫu)',
            N'Hồ sơ giảng viên mẫu phụ trách phát triển giao diện web. Video được ghi nguồn riêng trong từng bài; nội dung ghi chú dành cho môi trường demo.',
            N'https://images.unsplash.com/photo-1534528741775-53994a69daeb?auto=format&fit=crop&w=500&q=80'
        ),
        (
            N'demo.data@example.com',
            N'Giảng viên Dữ liệu (Mẫu)',
            N'Hồ sơ giảng viên mẫu phụ trách bảng tính và cơ sở dữ liệu. Bài học nhấn mạnh tính chính xác, kiểm tra kết quả và diễn giải dữ liệu có trách nhiệm.',
            N'https://images.unsplash.com/photo-1506794778202-cad84cf45f1d?auto=format&fit=crop&w=500&q=80'
        ),
        (
            N'demo.backend@example.com',
            N'Giảng viên Backend (Mẫu)',
            N'Hồ sơ giảng viên mẫu phụ trách TypeScript, Node.js và xử lý phía máy chủ. Thông tin liên hệ dùng miền example.com dành cho dữ liệu minh họa.',
            N'https://images.unsplash.com/photo-1531123897727-8f129e1688ce?auto=format&fit=crop&w=500&q=80'
        ),
        (
            N'demo.devops@example.com',
            N'Giảng viên Công cụ & DevOps (Mẫu)',
            N'Hồ sơ giảng viên mẫu phụ trách Git, Docker và quy trình phát triển phần mềm. Cần xác minh quyền sử dụng nguồn video trước khi triển khai thương mại.',
            N'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=500&q=80'
        );

    INSERT INTO dbo.GiangViens (HoTen, MoTa, AnhDaiDien, Email)
    SELECT seed.HoTen, seed.MoTa, seed.AnhDaiDien, seed.Email
    FROM @InstructorSeeds AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.GiangViens AS existing
        WHERE existing.Email = seed.Email
    );

    UPDATE instructor
    SET
        instructor.HoTen = seed.HoTen,
        instructor.MoTa = seed.MoTa,
        instructor.AnhDaiDien = seed.AnhDaiDien
    FROM dbo.GiangViens AS instructor
    INNER JOIN @InstructorSeeds AS seed ON seed.Email = instructor.Email;

    IF EXISTS
    (
        SELECT seed.Email
        FROM @InstructorSeeds AS seed
        LEFT JOIN dbo.GiangViens AS instructor ON instructor.Email = seed.Email
        GROUP BY seed.Email
        HAVING COUNT(instructor.Id) <> 1
    )
        THROW 51000, 'Could not uniquely create or locate all demo instructors.', 1;

    DECLARE @Categories TABLE
    (
        TenDanhMuc nvarchar(100) NOT NULL PRIMARY KEY,
        MoTa nvarchar(500) NOT NULL
    );

    INSERT INTO @Categories (TenDanhMuc, MoTa)
    VALUES
        (N'Lập trình cơ bản', N'Các khóa học lập trình dành cho người mới bắt đầu.'),
        (N'Phát triển Web', N'Công cụ và kỹ năng nền tảng để xây dựng website.'),
        (N'Tin học văn phòng', N'Kỹ năng sử dụng các công cụ văn phòng trong học tập và công việc.');

    INSERT INTO dbo.DanhMucs (TenDanhMuc, MoTa, HienThi)
    SELECT seed.TenDanhMuc, seed.MoTa, 1
    FROM @Categories AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.DanhMucs AS existing
        WHERE existing.TenDanhMuc = seed.TenDanhMuc
    );

    DECLARE @Courses TABLE
    (
        Slug nvarchar(200) NOT NULL PRIMARY KEY,
        TenKhoaHoc nvarchar(200) NOT NULL,
        MoTaNgan nvarchar(500) NOT NULL,
        MoTaChiTiet nvarchar(max) NOT NULL,
        ThoiLuong int NOT NULL,
        DanhMuc nvarchar(100) NOT NULL,
        GiaGoc decimal(18, 0) NOT NULL,
        GiaKhuyenMai decimal(18, 0) NULL,
        LaMienPhi bit NOT NULL,
        GiangVienEmail nvarchar(100) NOT NULL,
        AnhBia nvarchar(300) NOT NULL
    );

    INSERT INTO @Courses
    (
        Slug, TenKhoaHoc, MoTaNgan, MoTaChiTiet, ThoiLuong, DanhMuc,
        GiaGoc, GiaKhuyenMai, LaMienPhi, GiangVienEmail, AnhBia
    )
    VALUES
        (
            N'python-co-ban-demo',
            N'Python căn bản cho người mới',
            N'Làm quen cú pháp Python, kiểu dữ liệu, điều kiện, vòng lặp và hàm.',
            N'Khóa học demo gồm ba chương ngắn: nền tảng cú pháp, hàm và điều khiển luồng, cấu trúc dữ liệu và bài tập tổng hợp. Video tham khảo miễn phí từ Programming with Mosh.',
            400,
            N'Lập trình cơ bản',
            0,
            NULL,
            1,
            N'demo.programming@example.com',
            N'https://images.unsplash.com/photo-1526379095098-d400fd0bf935?auto=format&fit=crop&w=900&q=85'
        ),
        (
            N'react-co-ban-demo',
            N'ReactJS: xây dựng giao diện hiện đại',
            N'Tổ chức giao diện thành component và quản lý dữ liệu hiển thị bằng React.',
            N'Khóa học demo gồm ba chương ngắn: component và JSX, props và state, danh sách và biểu mẫu. Video tham khảo miễn phí từ freeCodeCamp.org.',
            340,
            N'Phát triển Web',
            199000,
            NULL,
            0,
            N'demo.frontend@example.com',
            N'https://images.unsplash.com/photo-1633356122544-f134324a6cee?auto=format&fit=crop&w=900&q=85'
        ),
        (
            N'sql-co-ban-demo',
            N'Cơ sở dữ liệu và SQL căn bản',
            N'Thiết kế bảng dữ liệu và truy vấn thông tin bằng SQL.',
            N'Khóa học demo gồm ba chương ngắn: mô hình dữ liệu quan hệ, truy vấn và nối bảng, ràng buộc cùng cập nhật an toàn. Video tham khảo sử dụng MySQL; cú pháp có thể khác đôi chút khi chuyển sang SQL Server.',
            310,
            N'Lập trình cơ bản',
            0,
            NULL,
            1,
            N'demo.data@example.com',
            N'https://images.unsplash.com/photo-1558494949-ef010cbdcc31?auto=format&fit=crop&w=900&q=85'
        ),
        (
            N'excel-co-ban-demo',
            N'Excel căn bản và thực hành',
            N'Làm quen bảng tính, công thức và các thao tác Excel thông dụng.',
            N'Khóa học demo gồm ba chương ngắn: tổ chức bảng dữ liệu, công thức và hàm, tổng hợp và trình bày kết quả. Video tham khảo miễn phí từ freeCodeCamp.org.',
            280,
            N'Tin học văn phòng',
            0,
            NULL,
            1,
            N'demo.data@example.com',
            N'https://images.unsplash.com/photo-1460925895917-afdab827c52f?auto=format&fit=crop&w=900&q=85'
        );

    IF EXISTS
    (
        SELECT existing.Slug
        FROM dbo.KhoaHocs AS existing
        INNER JOIN @Courses AS seed ON seed.Slug = existing.Slug
        GROUP BY existing.Slug
        HAVING COUNT(*) > 1
    )
        THROW 51001, 'A selected course slug is duplicated; resolve duplicates before running this script.', 1;

    INSERT INTO dbo.KhoaHocs
    (
        TenKhoaHoc, Slug, MoTaNgan, MoTaChiTiet, GiaGoc, GiaKhuyenMai,
        AnhBia, CapDo, ThoiLuong, TrangThai, NoiBat, NgayTao, DanhMucId,
        GiangVienId, LaMienPhi
    )
    SELECT
        seed.TenKhoaHoc,
        seed.Slug,
        seed.MoTaNgan,
        seed.MoTaChiTiet,
        seed.GiaGoc,
        seed.GiaKhuyenMai,
        seed.AnhBia,
        0,
        seed.ThoiLuong,
        1,
        0,
        GETDATE(),
        category.Id,
        instructor.Id,
        seed.LaMienPhi
    FROM @Courses AS seed
    INNER JOIN dbo.DanhMucs AS category ON category.TenDanhMuc = seed.DanhMuc
    INNER JOIN dbo.GiangViens AS instructor ON instructor.Email = seed.GiangVienEmail
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.KhoaHocs AS existing
        WHERE existing.Slug = seed.Slug
    );

    UPDATE course
    SET
        course.TenKhoaHoc = seed.TenKhoaHoc,
        course.MoTaNgan = seed.MoTaNgan,
        course.MoTaChiTiet = seed.MoTaChiTiet,
        course.GiaGoc = seed.GiaGoc,
        course.GiaKhuyenMai = seed.GiaKhuyenMai,
        course.AnhBia = seed.AnhBia,
        course.CapDo = 0,
        course.ThoiLuong = seed.ThoiLuong,
        course.TrangThai = 1,
        course.DanhMucId = category.Id,
        course.GiangVienId = instructor.Id,
        course.LaMienPhi = seed.LaMienPhi
    FROM dbo.KhoaHocs AS course
    INNER JOIN @Courses AS seed ON seed.Slug = course.Slug
    INNER JOIN dbo.DanhMucs AS category ON category.TenDanhMuc = seed.DanhMuc
    INNER JOIN dbo.GiangViens AS instructor ON instructor.Email = seed.GiangVienEmail;

    DECLARE @Chapters TABLE
    (
        CourseSlug nvarchar(200) NOT NULL,
        ChapterOrder int NOT NULL,
        TenChuong nvarchar(200) NOT NULL,
        PRIMARY KEY (CourseSlug, ChapterOrder)
    );

    INSERT INTO @Chapters (CourseSlug, ChapterOrder, TenChuong)
    VALUES
        (N'python-co-ban-demo', 1, N'Nền tảng cú pháp và dữ liệu'),
        (N'python-co-ban-demo', 2, N'Điều khiển luồng và hàm'),
        (N'python-co-ban-demo', 3, N'Cấu trúc dữ liệu và bài tập thực hành'),
        (N'react-co-ban-demo', 1, N'Component và JSX'),
        (N'react-co-ban-demo', 2, N'Props, state và sự kiện'),
        (N'react-co-ban-demo', 3, N'Danh sách, biểu mẫu và tổng kết'),
        (N'sql-co-ban-demo', 1, N'Mô hình quan hệ và truy vấn SELECT'),
        (N'sql-co-ban-demo', 2, N'Điều kiện, JOIN và tổng hợp'),
        (N'sql-co-ban-demo', 3, N'Ràng buộc và cập nhật an toàn'),
        (N'excel-co-ban-demo', 1, N'Tổ chức bảng dữ liệu và công thức'),
        (N'excel-co-ban-demo', 2, N'Hàm thiết yếu và kiểm tra kết quả'),
        (N'excel-co-ban-demo', 3, N'Tổng hợp, biểu đồ và báo cáo');

    INSERT INTO dbo.ChuongHocs (TenChuong, ThuTu, KhoaHocId)
    SELECT seed.TenChuong, seed.ChapterOrder, course.Id
    FROM @Chapters AS seed
    INNER JOIN dbo.KhoaHocs AS course ON course.Slug = seed.CourseSlug
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.ChuongHocs AS existing
        WHERE existing.KhoaHocId = course.Id
          AND existing.ThuTu = seed.ChapterOrder
    );

    UPDATE chapter
    SET chapter.TenChuong = seed.TenChuong
    FROM dbo.ChuongHocs AS chapter
    INNER JOIN dbo.KhoaHocs AS course ON course.Id = chapter.KhoaHocId
    INNER JOIN @Chapters AS seed
        ON seed.CourseSlug = course.Slug
       AND seed.ChapterOrder = chapter.ThuTu;

    DECLARE @Lessons TABLE
    (
        CourseSlug nvarchar(200) NOT NULL,
        ChapterOrder int NOT NULL,
        TieuDe nvarchar(200) NOT NULL,
        VideoUrl nvarchar(500) NULL,
        NoiDung nvarchar(max) NOT NULL,
        ThoiLuong int NOT NULL,
        HocThu bit NOT NULL,
        PRIMARY KEY (CourseSlug, ChapterOrder)
    );

    INSERT INTO @Lessons
    (
        CourseSlug, ChapterOrder, TieuDe, VideoUrl, NoiDung, ThoiLuong, HocThu
    )
    VALUES
        (
            N'python-co-ban-demo', 1,
            N'Python: cú pháp, kiểu dữ liệu và chương trình đầu tiên',
            N'https://www.youtube.com/watch?v=_uQrJ0TkZlc',
            N'MỤC TIÊU
Thiết lập môi trường chạy Python và viết được chương trình ngắn có đầu vào, bước xử lý và kết quả rõ ràng.

KIẾN THỨC TRỌNG TÂM
Làm quen với biến, kiểu số, chuỗi, giá trị logic, phép toán và biểu thức. Chọn tên biến mô tả đúng ý nghĩa; chuyển đổi dữ liệu đầu vào trước khi tính toán; dùng thông báo lỗi để tìm dòng phát sinh và kiểm tra giả định về kiểu dữ liệu. Phân biệt dữ liệu người dùng nhập với dữ liệu đã được xác thực.

THỰC HÀNH
Viết chương trình tính điểm trung bình từ một danh sách điểm hợp lệ. Kiểm tra trường hợp danh sách rỗng, giá trị ngoài khoảng cho phép và dữ liệu không phải số; hiển thị kết quả cùng thông báo dễ hiểu.

TIÊU CHÍ HOÀN THÀNH
Chương trình xử lý đúng bộ dữ liệu bình thường lẫn dữ liệu biên. Video tham khảo: Programming with Mosh.',
            360,
            1
        ),
        (
            N'python-co-ban-demo', 2,
            N'Python: điều kiện, vòng lặp và hàm',
            NULL,
            N'MỤC TIÊU
Điều khiển luồng chương trình bằng điều kiện và vòng lặp; đóng gói phép xử lý thành hàm có đầu vào, đầu ra rõ ràng.

NỘI DUNG
Dùng if/elif/else cho các nhánh nghiệp vụ loại trừ nhau; chọn for khi duyệt một tập phần tử và while khi điều kiện dừng phụ thuộc trạng thái. Khi viết hàm, xác định trách nhiệm duy nhất, tham số cần thiết và kết quả trả về. Tránh lặp lại cùng một logic ở nhiều nơi; đặt tên hàm theo hành động và kiểm tra trường hợp đầu vào rỗng.

THỰC HÀNH
Tách chương trình tính điểm thành các hàm kiểm tra điểm, tính trung bình và phân loại. Chạy từng hàm với dữ liệu mẫu độc lập trước khi nối thành luồng hoàn chỉnh.

TIÊU CHÍ HOÀN THÀNH
Luồng xử lý dễ theo dõi, mỗi hàm có một mục đích chính và kết quả đúng ở ít nhất ba trường hợp thử.',
            20,
            0
        ),
        (
            N'python-co-ban-demo', 3,
            N'Python: cấu trúc dữ liệu và bài tập tổng hợp',
            NULL,
            N'MỤC TIÊU
Chọn cấu trúc dữ liệu phù hợp và áp dụng kiến thức đã học vào một bài toán nhỏ có thể kiểm thử.

NỘI DUNG
List phù hợp với danh sách có thứ tự và có thể thay đổi; tuple dành cho nhóm giá trị ít thay đổi; dictionary biểu diễn dữ liệu theo cặp khóa và giá trị. Thực hành thêm, sửa, duyệt và tìm phần tử; kiểm tra khóa trước khi truy cập; xử lý lỗi có thể dự đoán thay vì bỏ qua mọi ngoại lệ.

BÀI TẬP
Tạo dictionary lưu mã học viên, họ tên và điểm. Viết chức năng thêm, tìm theo mã và tính trung bình; thử mã trùng, mã không tồn tại và danh sách rỗng.

TIÊU CHÍ HOÀN THÀNH
Dữ liệu được tổ chức hợp lý, đầu vào được kiểm tra và người học giải thích được vì sao chọn cấu trúc đó.',
            20,
            0
        ),
        (
            N'react-co-ban-demo', 1,
            N'React: component và JSX',
            N'https://www.youtube.com/watch?v=bMknfKXIFA8',
            N'MỤC TIÊU
Chia giao diện thành các component nhỏ, có trách nhiệm rõ ràng và có thể dùng lại.

KIẾN THỨC TRỌNG TÂM
JSX mô tả cấu trúc giao diện bằng cú pháp gần với HTML nhưng vẫn là biểu thức JavaScript. Tách phần hiển thị lặp lại thành component; đặt tên component theo vai trò; truyền dữ liệu qua props thay vì tạo dữ liệu cứng ở nhiều nơi. Giữ component dễ đọc và tránh để một component vừa xử lý dữ liệu, vừa quản lý biểu mẫu, vừa dựng toàn bộ trang.

THỰC HÀNH
Tạo CourseCard nhận tiêu đề, cấp độ và trạng thái; dùng component danh sách để hiển thị nhiều khóa học mẫu. Truyền dữ liệu qua props và kiểm tra giao diện với số lượng phần tử khác nhau.

TIÊU CHÍ HOÀN THÀNH
Component được tách hợp lý, không lặp markup và có thể giải thích luồng dữ liệu từ component cha xuống component con. Video tham khảo: freeCodeCamp.org.',
            300,
            1
        ),
        (
            N'react-co-ban-demo', 2,
            N'React: props, state và sự kiện',
            NULL,
            N'MỤC TIÊU
Phân biệt dữ liệu nhận từ component cha với trạng thái do component quản lý, đồng thời cập nhật giao diện theo thao tác người dùng.

NỘI DUNG
Props là đầu vào chỉ đọc; state biểu diễn dữ liệu thay đổi trong thời gian sử dụng. Xử lý sự kiện bằng hàm và cập nhật state theo cách bất biến, không sửa trực tiếp object hoặc mảng đang được quản lý. Đặt state tại component gần nhất có thể chia sẻ dữ liệu cho các phần liên quan; tránh lưu trùng cùng một giá trị ở nhiều nơi.

THỰC HÀNH
Thêm nút yêu thích và bộ lọc khóa học. Khi người dùng bấm nút, cập nhật đúng khóa được chọn; khi lọc, giữ dữ liệu gốc và tạo danh sách hiển thị mới.

TIÊU CHÍ HOÀN THÀNH
Trạng thái cập nhật đúng, thao tác trên một thẻ không làm thay đổi các thẻ khác và giao diện phản ánh dữ liệu hiện tại.',
            20,
            0
        ),
        (
            N'react-co-ban-demo', 3,
            N'React: danh sách, biểu mẫu và hoàn thiện giao diện',
            NULL,
            N'MỤC TIÊU
Hiển thị danh sách ổn định, thu thập dữ liệu hợp lệ từ biểu mẫu và xử lý các trạng thái giao diện thường gặp.

QUY TRÌNH
Dùng map để dựng danh sách và cung cấp key ổn định theo mã bản ghi. Với biểu mẫu, kiểm tra trường bắt buộc và định dạng trước khi thêm dữ liệu. Thiết kế trạng thái danh sách rỗng, không có kết quả và lỗi để người dùng biết bước tiếp theo.

BÀI TẬP
Hoàn thiện màn hình quản lý khóa học với chức năng tìm kiếm, lọc theo cấp độ và thêm một bản ghi mẫu. Tách biểu mẫu, danh sách và thông báo thành các component có trách nhiệm riêng.

TIÊU CHÍ HOÀN THÀNH
Không có cảnh báo key, dữ liệu sai bị từ chối và giao diện phản hồi rõ ràng khi danh sách rỗng.',
            20,
            0
        ),
        (
            N'sql-co-ban-demo', 1,
            N'SQL: mô hình quan hệ và truy vấn SELECT',
            N'https://www.youtube.com/watch?v=HXV3zeQKqGY',
            N'MỤC TIÊU
Hiểu cách tổ chức dữ liệu thành bảng quan hệ và viết truy vấn đọc dữ liệu có chủ đích.

KIẾN THỨC TRỌNG TÂM
Xác định thực thể, thuộc tính, khóa chính và quan hệ giữa các bảng. Dùng SELECT để lấy đúng cột cần thiết, WHERE để lọc, ORDER BY để sắp xếp. Phân biệt dữ liệu lưu trong bảng với kết quả truy vấn; kiểm tra kiểu dữ liệu và giá trị rỗng trước khi diễn giải kết quả.

THỰC HÀNH
Tạo mô hình đơn giản gồm danh mục, khóa học và đăng ký. Viết truy vấn liệt kê khóa học đang mở, lọc theo danh mục và sắp xếp theo tên; kiểm tra kết quả trên một tập dữ liệu nhỏ có thể đối chiếu thủ công.

TIÊU CHÍ HOÀN THÀNH
Truy vấn trả đúng phạm vi, không lấy cột thừa và giải thích được khóa chính của từng bảng. Video tham khảo dùng MySQL: freeCodeCamp.org.',
            270,
            1
        ),
        (
            N'sql-co-ban-demo', 2,
            N'SQL: điều kiện, JOIN và tổng hợp',
            NULL,
            N'MỤC TIÊU
Kết hợp thông tin từ nhiều bảng và tạo thống kê có thể kiểm chứng.

NỘI DUNG
Dùng INNER JOIN khi cần bản ghi có quan hệ ở cả hai phía; dùng LEFT JOIN khi muốn giữ toàn bộ bản ghi bên trái kể cả chưa có dữ liệu liên quan. GROUP BY cùng COUNT, SUM hoặc AVG để tổng hợp theo nhóm. Sau mỗi lần thêm JOIN, kiểm tra số dòng để phát hiện nhân bản do quan hệ một-nhiều; đặt bí danh dễ hiểu và điều kiện nối đúng khóa.

THỰC HÀNH
Lập báo cáo số khóa học theo danh mục và số lượt đăng ký theo khóa. Tìm khóa chưa có đăng ký bằng LEFT JOIN và kiểm tra kết quả với dữ liệu mẫu.

TIÊU CHÍ HOÀN THÀNH
Số liệu tổng hợp khớp với dữ liệu gốc và người học giải thích được vì sao chọn loại JOIN đó.',
            20,
            0
        ),
        (
            N'sql-co-ban-demo', 3,
            N'SQL: ràng buộc và cập nhật dữ liệu an toàn',
            NULL,
            N'MỤC TIÊU
Bảo vệ tính nhất quán của dữ liệu và thực hiện thay đổi trong phạm vi đã xác nhận.

KIẾN THỨC TRỌNG TÂM
Dùng khóa ngoại để ngăn quan hệ mồ côi và ràng buộc để giới hạn giá trị không hợp lệ. Trước UPDATE hoặc DELETE, chạy SELECT với cùng điều kiện WHERE để xem đúng những dòng bị tác động. Dùng transaction khi nhiều thao tác cần cùng thành công hoặc cùng hoàn tác; kiểm tra kết quả trước khi commit. Video giới thiệu cú pháp MySQL nên một số chi tiết cần điều chỉnh khi làm việc với SQL Server.

THỰC HÀNH
Thêm một khóa học và đăng ký mẫu, thử cập nhật mô tả rồi kiểm tra số dòng. Dùng transaction để thử xóa khóa đang có đăng ký và quan sát cách ràng buộc bảo vệ dữ liệu.

TIÊU CHÍ HOÀN THÀNH
Không tạo bản ghi mồ côi, mọi thay đổi có phạm vi rõ và biết rollback khi kết quả chưa đúng.',
            20,
            0
        ),
        (
            N'excel-co-ban-demo', 1,
            N'Excel: tổ chức dữ liệu và công thức nền tảng',
            N'https://www.youtube.com/watch?v=Vl0H-qTclOg',
            N'MỤC TIÊU
Tạo bảng dữ liệu dễ đọc, dùng công thức cơ bản và kiểm tra kết quả trước khi chia sẻ.

KIẾN THỨC TRỌNG TÂM
Nhận biết workbook, worksheet, ô và vùng dữ liệu; đặt tiêu đề cột nhất quán; định dạng ngày và số phù hợp. Thực hành tham chiếu ô, SUM và AVERAGE; phân biệt tham chiếu tương đối với tham chiếu tuyệt đối khi sao chép công thức. Giữ dữ liệu gốc để có thể đối chiếu và tránh nhập kết quả tính tay đè lên công thức.

THỰC HÀNH
Tạo bảng điểm theo mã học viên, môn và điểm; tính trung bình từng học viên và kiểm tra một vài hàng bằng phép tính độc lập. Thử trường hợp ô trống và dữ liệu sai định dạng.

TIÊU CHÍ HOÀN THÀNH
Công thức bao phủ đúng vùng dữ liệu, kết quả đối chiếu hợp lý và bảng có thể đọc mà không cần giải thích thêm. Video tham khảo: freeCodeCamp.org.',
            240,
            1
        ),
        (
            N'excel-co-ban-demo', 2,
            N'Excel: hàm điều kiện và kiểm tra kết quả',
            NULL,
            N'MỤC TIÊU
Dùng hàm điều kiện để phân loại dữ liệu và phát hiện lỗi thường gặp trong bảng tính.

NỘI DUNG
Thực hành IF để phân loại theo ngưỡng, COUNTIF để đếm theo điều kiện và xử lý tham chiếu khi sao chép công thức. Kiểm tra vùng tính có bao phủ đủ hàng, ô trống có được xử lý nhất quán và dữ liệu số có bị lưu nhầm thành văn bản hay không. Đối chiếu tổng trước và sau lọc để phát hiện bản ghi bị bỏ sót.

THỰC HÀNH
Thêm cột xếp loại điểm, lọc theo môn và thống kê số học viên đạt yêu cầu. Thử thay đổi ngưỡng phân loại, sau đó kiểm tra vài kết quả ở hai phía của ngưỡng.

TIÊU CHÍ HOÀN THÀNH
Không còn lỗi công thức, quy tắc phân loại được ghi rõ và kết quả có thể tái kiểm tra.',
            20,
            0
        ),
        (
            N'excel-co-ban-demo', 3,
            N'Excel: tổng hợp, biểu đồ và báo cáo',
            NULL,
            N'MỤC TIÊU
Chuyển bảng dữ liệu thành báo cáo ngắn, trực quan và không gây hiểu sai.

QUY TRÌNH
Chuyển vùng dữ liệu thành bảng, dùng sort và filter để trả lời câu hỏi cụ thể, sau đó tổng hợp số lượng theo nhóm. Chọn biểu đồ cột khi so sánh nhóm; đặt tiêu đề, đơn vị và nhãn rõ ràng. Giữ tỷ lệ trục phù hợp, ghi nguồn dữ liệu và không chọn cách trình bày làm phóng đại khác biệt.

BÀI TẬP
Tạo báo cáo kết quả học tập theo môn gồm số học viên, điểm trung bình và biểu đồ phù hợp. Viết ba nhận xét có thể kiểm chứng từ bảng tổng hợp.

TIÊU CHÍ HOÀN THÀNH
Người xem hiểu câu hỏi, cách đọc biểu đồ và nguồn của các con số; tổng báo cáo khớp với bảng gốc.',
            20,
            0
        );

    UPDATE lesson
    SET
        lesson.VideoUrl = seed.VideoUrl,
        lesson.NoiDung = seed.NoiDung,
        lesson.ThoiLuong = seed.ThoiLuong,
        lesson.ThuTu = 1,
        lesson.HocThu = seed.HocThu,
        lesson.ChuongHocId = chapter.Id
    FROM dbo.BaiHocs AS lesson
    INNER JOIN dbo.ChuongHocs AS oldChapter ON oldChapter.Id = lesson.ChuongHocId
    INNER JOIN dbo.KhoaHocs AS course ON course.Id = oldChapter.KhoaHocId
    INNER JOIN @Lessons AS seed
        ON seed.CourseSlug = course.Slug
       AND seed.TieuDe = lesson.TieuDe
    INNER JOIN dbo.ChuongHocs AS chapter
        ON chapter.KhoaHocId = course.Id
       AND chapter.ThuTu = seed.ChapterOrder;

    INSERT INTO dbo.BaiHocs
    (
        TieuDe, VideoUrl, NoiDung, ThoiLuong, ThuTu, HocThu, ChuongHocId
    )
    SELECT
        seed.TieuDe,
        seed.VideoUrl,
        seed.NoiDung,
        seed.ThoiLuong,
        1,
        seed.HocThu,
        chapter.Id
    FROM @Lessons AS seed
    INNER JOIN dbo.KhoaHocs AS course ON course.Slug = seed.CourseSlug
    INNER JOIN dbo.ChuongHocs AS chapter
        ON chapter.KhoaHocId = course.Id
       AND chapter.ThuTu = seed.ChapterOrder
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.BaiHocs AS existing
        INNER JOIN dbo.ChuongHocs AS existingChapter ON existingChapter.Id = existing.ChuongHocId
        WHERE existingChapter.KhoaHocId = course.Id
          AND existing.TieuDe = seed.TieuDe
    );

    -- Demo-only users, vouchers, invoices, enrollments, and reviews for the previous month's reports.
    DECLARE @CurrentMonthStart date =
        DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
    DECLARE @PreviousMonthStart date = DATEADD(MONTH, -1, @CurrentMonthStart);
    DECLARE @StudentRoleId nvarchar(450);

    SELECT @StudentRoleId = role.Id
    FROM dbo.AspNetRoles AS role
    WHERE role.NormalizedName = N'STUDENT';

    IF @StudentRoleId IS NULL
        THROW 51002, 'The Student role must exist before seeding demo students.', 1;

    DECLARE @DemoUsers TABLE
    (
        StudentNo int NOT NULL PRIMARY KEY,
        HoTen nvarchar(100) NOT NULL,
        Email nvarchar(256) NOT NULL UNIQUE,
        PhoneNumber nvarchar(30) NOT NULL,
        CreatedDay int NOT NULL
    );

    INSERT INTO @DemoUsers (StudentNo, HoTen, Email, PhoneNumber, CreatedDay)
    VALUES
        (1, N'Nguyễn Minh An', N'demo.hocvien01@example.com', N'0000000001', 1),
        (2, N'Trần Thu Hà', N'demo.hocvien02@example.com', N'0000000002', 2),
        (3, N'Lê Quốc Bảo', N'demo.hocvien03@example.com', N'0000000003', 3),
        (4, N'Phạm Ngọc Mai', N'demo.hocvien04@example.com', N'0000000004', 4),
        (5, N'Võ Thành Nam', N'demo.hocvien05@example.com', N'0000000005', 5),
        (6, N'Đặng Khánh Linh', N'demo.hocvien06@example.com', N'0000000006', 6),
        (7, N'Bùi Gia Huy', N'demo.hocvien07@example.com', N'0000000007', 7),
        (8, N'Phan Thảo Vy', N'demo.hocvien08@example.com', N'0000000008', 8),
        (9, N'Đỗ Hoàng Long', N'demo.hocvien09@example.com', N'0000000009', 9),
        (10, N'Huỳnh Mỹ Duyên', N'demo.hocvien10@example.com', N'0000000010', 10);

    INSERT INTO dbo.AspNetUsers
    (
        Id, HoTen, AnhDaiDien, NgayTao, UserName, NormalizedUserName,
        Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp,
        ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled,
        LockoutEnd, LockoutEnabled, AccessFailedCount, NgaySinh,
        DongYCongKhaiTotNghiep, DaXacThuc, ThongBaoTickXanhChuaDoc
    )
    SELECT
        CONVERT(nvarchar(450), NEWID()),
        seed.HoTen,
        N'/images/default-avatar.svg',
        DATEADD(DAY, seed.CreatedDay - 1, CONVERT(datetime2, @PreviousMonthStart)),
        seed.Email,
        UPPER(seed.Email),
        seed.Email,
        UPPER(seed.Email),
        0,
        NULL,
        CONVERT(nvarchar(36), NEWID()),
        CONVERT(nvarchar(36), NEWID()),
        seed.PhoneNumber,
        0,
        0,
        NULL,
        0,
        0,
        NULL,
        0,
        0,
        0
    FROM @DemoUsers AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.AspNetUsers AS existing
        WHERE existing.NormalizedEmail = UPPER(seed.Email)
           OR existing.NormalizedUserName = UPPER(seed.Email)
    );

    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
    SELECT userAccount.Id, @StudentRoleId
    FROM @DemoUsers AS seed
    INNER JOIN dbo.AspNetUsers AS userAccount
        ON userAccount.NormalizedEmail = UPPER(seed.Email)
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.AspNetUserRoles AS existing
        WHERE existing.UserId = userAccount.Id
          AND existing.RoleId = @StudentRoleId
    );

    DECLARE @VoucherSeeds TABLE
    (
        Ma nvarchar(50) NOT NULL PRIMARY KEY,
        PhanTram int NOT NULL,
        SoLuong int NOT NULL,
        CongKhai bit NOT NULL
    );

    INSERT INTO @VoucherSeeds (Ma, PhanTram, SoLuong, CongKhai)
    VALUES
        (N'DEMO-THANGTRUOC10', 10, 98, 1),
        (N'DEMO-HOCVIEN15', 15, 48, 1),
        (N'DEMO-CUOITUAN20', 20, 28, 1),
        (N'DEMO-VIP25', 25, 20, 0);

    INSERT INTO dbo.MaGiamGias
    (
        Ma, PhanTram, NgayBatDau, NgayHetHan, SoLuong, KichHoat, CongKhai
    )
    SELECT
        seed.Ma,
        seed.PhanTram,
        @PreviousMonthStart,
        DATEADD(DAY, -1, DATEADD(MONTH, 2, @CurrentMonthStart)),
        seed.SoLuong,
        1,
        seed.CongKhai
    FROM @VoucherSeeds AS seed
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.MaGiamGias AS existing
        WHERE existing.Ma = seed.Ma
    );

    UPDATE voucher
    SET
        voucher.PhanTram = seed.PhanTram,
        voucher.NgayBatDau = @PreviousMonthStart,
        voucher.NgayHetHan = DATEADD(DAY, -1, DATEADD(MONTH, 2, @CurrentMonthStart)),
        voucher.SoLuong = seed.SoLuong,
        voucher.KichHoat = 1,
        voucher.CongKhai = seed.CongKhai
    FROM dbo.MaGiamGias AS voucher
    INNER JOIN @VoucherSeeds AS seed ON seed.Ma = voucher.Ma;

    DECLARE @OrderSeeds TABLE
    (
        OrderNo int NOT NULL PRIMARY KEY,
        StudentNo int NOT NULL,
        DayOffset int NOT NULL,
        VoucherCode nvarchar(50) NULL,
        TrangThai int NOT NULL,
        PhuongThucThanhToan nvarchar(50) NOT NULL
    );

    INSERT INTO @OrderSeeds
        (OrderNo, StudentNo, DayOffset, VoucherCode, TrangThai, PhuongThucThanhToan)
    VALUES
        (1, 1, 1, N'DEMO-THANGTRUOC10', 1, N'Chuyển khoản'),
        (2, 2, 3, N'DEMO-HOCVIEN15', 1, N'PayOS'),
        (3, 3, 5, NULL, 1, N'Chuyển khoản'),
        (4, 4, 8, N'DEMO-THANGTRUOC10', 1, N'PayOS'),
        (5, 5, 11, N'DEMO-CUOITUAN20', 1, N'Chuyển khoản'),
        (6, 6, 14, NULL, 1, N'PayOS'),
        (7, 7, 17, N'DEMO-HOCVIEN15', 1, N'Chuyển khoản'),
        (8, 8, 20, N'DEMO-CUOITUAN20', 1, N'PayOS'),
        (9, 9, 23, NULL, 0, N'Chuyển khoản'),
        (10, 10, 26, NULL, 2, N'PayOS');

    INSERT INTO dbo.DonHangs
    (
        UserId, NgayDat, TongTien, SoTienGiam, ThanhTien, TrangThai,
        PhuongThucThanhToan, MaGiaoDich, NgayThanhToan, GhiChu, MaGiamGiaId,
        HoTenNguoiNhan, SoDienThoaiNguoiNhan, EmailNguoiNhan, DiaChiXuatHoaDon
    )
    SELECT
        userAccount.Id,
        orderDate.NgayDat,
        amount.TongTien,
        discount.SoTienGiam,
        amount.TongTien - discount.SoTienGiam,
        seed.TrangThai,
        seed.PhuongThucThanhToan,
        CONCAT(
            N'DEMO-',
            CONVERT(char(6), @PreviousMonthStart, 112),
            N'-',
            RIGHT(CONCAT(N'000', seed.OrderNo), 3)),
        CASE WHEN seed.TrangThai = 1 THEN orderDate.NgayDat ELSE NULL END,
        N'Dữ liệu minh họa - không phải giao dịch thật.',
        voucher.Id,
        demoUser.HoTen,
        demoUser.PhoneNumber,
        demoUser.Email,
        N'Địa chỉ mẫu - dữ liệu minh họa'
    FROM @OrderSeeds AS seed
    INNER JOIN @DemoUsers AS demoUser ON demoUser.StudentNo = seed.StudentNo
    INNER JOIN dbo.AspNetUsers AS userAccount
        ON userAccount.NormalizedEmail = UPPER(demoUser.Email)
    INNER JOIN dbo.KhoaHocs AS course
        ON course.Slug = N'react-co-ban-demo'
       AND course.LaMienPhi = 0
    LEFT JOIN dbo.MaGiamGias AS voucher ON voucher.Ma = seed.VoucherCode
    CROSS APPLY
    (
        SELECT
            CONVERT(
                datetime2,
                DATEADD(
                    HOUR,
                    10 + seed.OrderNo,
                    DATEADD(DAY, seed.DayOffset, CONVERT(datetime2, @PreviousMonthStart)))) AS NgayDat
    ) AS orderDate
    CROSS APPLY
    (
        SELECT CONVERT(decimal(18, 0), COALESCE(course.GiaKhuyenMai, course.GiaGoc)) AS TongTien
    ) AS amount
    CROSS APPLY
    (
        SELECT CONVERT(
            decimal(18, 0),
            ROUND(amount.TongTien * COALESCE(voucher.PhanTram, 0) / 100.0, 0)) AS SoTienGiam
    ) AS discount
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.DonHangs AS existing
        WHERE existing.MaGiaoDich = CONCAT(
            N'DEMO-',
            CONVERT(char(6), @PreviousMonthStart, 112),
            N'-',
            RIGHT(CONCAT(N'000', seed.OrderNo), 3))
    );

    INSERT INTO dbo.ChiTietDonHangs (DonHangId, KhoaHocId, DonGia)
    SELECT
        orderHeader.Id,
        course.Id,
        COALESCE(course.GiaKhuyenMai, course.GiaGoc)
    FROM dbo.DonHangs AS orderHeader
    INNER JOIN @DemoUsers AS demoUser
        ON demoUser.Email = orderHeader.EmailNguoiNhan
    INNER JOIN dbo.KhoaHocs AS course ON course.Slug = N'react-co-ban-demo'
    WHERE orderHeader.MaGiaoDich LIKE CONCAT(
              N'DEMO-',
              CONVERT(char(6), @PreviousMonthStart, 112),
              N'-%')
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.ChiTietDonHangs AS existing
          WHERE existing.DonHangId = orderHeader.Id
            AND existing.KhoaHocId = course.Id
      );

    INSERT INTO dbo.DangKyKhoaHocs
    (
        UserId, KhoaHocId, NgayDangKy, LastActivityAt, BaiHocCuoiCungId, DonHangId
    )
    SELECT
        orderHeader.UserId,
        orderDetail.KhoaHocId,
        orderHeader.NgayDat,
        orderHeader.NgayDat,
        NULL,
        orderHeader.Id
    FROM dbo.DonHangs AS orderHeader
    INNER JOIN @DemoUsers AS demoUser
        ON demoUser.Email = orderHeader.EmailNguoiNhan
    INNER JOIN dbo.ChiTietDonHangs AS orderDetail ON orderDetail.DonHangId = orderHeader.Id
    WHERE orderHeader.TrangThai = 1
      AND orderHeader.MaGiaoDich LIKE CONCAT(
              N'DEMO-',
              CONVERT(char(6), @PreviousMonthStart, 112),
              N'-%')
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.DangKyKhoaHocs AS existing
          WHERE existing.UserId = orderHeader.UserId
            AND existing.KhoaHocId = orderDetail.KhoaHocId
      );

    DECLARE @ReviewSeeds TABLE
    (
        StudentNo int NOT NULL PRIMARY KEY,
        SoSao int NOT NULL,
        NoiDung nvarchar(1000) NOT NULL,
        DayOffset int NOT NULL,
        DaDuyet bit NOT NULL
    );

    INSERT INTO @ReviewSeeds (StudentNo, SoSao, NoiDung, DayOffset, DaDuyet)
    VALUES
        (1, 5, N'Nội dung rõ ràng, bài thực hành giúp tôi áp dụng kiến thức ngay.', 4, 1),
        (2, 5, N'Giảng viên giải thích dễ hiểu, các chương được sắp xếp hợp lý.', 6, 1),
        (3, 4, N'Khóa học hữu ích, tôi muốn có thêm bài tập nâng cao.', 9, 1),
        (4, 5, N'Ví dụ thực tế và phần tổng kết rất tốt.', 12, 1),
        (5, 4, N'Tiến độ vừa phải, nội dung phù hợp cho người mới học.', 15, 1),
        (6, 5, N'Tôi đã hoàn thành một giao diện nhỏ sau khi học xong.', 18, 1),
        (7, 3, N'Bài học ổn, mong có thêm phần hướng dẫn dự án hoàn chỉnh.', 21, 0),
        (8, 4, N'Kiến thức có thể áp dụng vào dự án cá nhân.', 24, 1);

    INSERT INTO dbo.DanhGias (UserId, KhoaHocId, SoSao, NoiDung, NgayDanhGia, DaDuyet)
    SELECT
        userAccount.Id,
        course.Id,
        seed.SoSao,
        seed.NoiDung,
        DATEADD(DAY, seed.DayOffset, CONVERT(datetime2, @PreviousMonthStart)),
        seed.DaDuyet
    FROM @ReviewSeeds AS seed
    INNER JOIN @DemoUsers AS demoUser ON demoUser.StudentNo = seed.StudentNo
    INNER JOIN dbo.AspNetUsers AS userAccount
        ON userAccount.NormalizedEmail = UPPER(demoUser.Email)
    INNER JOIN dbo.KhoaHocs AS course ON course.Slug = N'react-co-ban-demo'
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.DanhGias AS existing
        WHERE existing.UserId = userAccount.Id
          AND existing.KhoaHocId = course.Id
    );

    SELECT DISTINCT
        course.TenKhoaHoc,
        category.TenDanhMuc,
        instructor.HoTen AS GiangVien,
        instructor.AnhDaiDien,
        course.GiaGoc,
        course.LaMienPhi,
        chapter.ThuTu AS ThuTuChuong,
        chapter.TenChuong,
        lesson.TieuDe AS BaiHoc,
        lesson.VideoUrl,
        LEN(lesson.NoiDung) AS NoiDungKyTu,
        course.AnhBia
    FROM dbo.KhoaHocs AS course
    INNER JOIN @Courses AS seed ON seed.Slug = course.Slug
    INNER JOIN dbo.DanhMucs AS category ON category.Id = course.DanhMucId
    INNER JOIN dbo.GiangViens AS instructor ON instructor.Id = course.GiangVienId
    INNER JOIN dbo.ChuongHocs AS chapter ON chapter.KhoaHocId = course.Id
    INNER JOIN dbo.BaiHocs AS lesson ON lesson.ChuongHocId = chapter.Id
    INNER JOIN @Lessons AS lessonSeed
        ON lessonSeed.CourseSlug = course.Slug
       AND lessonSeed.TieuDe = lesson.TieuDe
    ORDER BY course.TenKhoaHoc, chapter.ThuTu;

    SELECT
        @PreviousMonthStart AS ThangTu,
        DATEADD(DAY, -1, @CurrentMonthStart) AS ThangDen,
        COUNT(*) AS TongDonHang,
        SUM(CASE WHEN orderHeader.TrangThai = 1 THEN 1 ELSE 0 END) AS DonDaThanhToan,
        COALESCE(SUM(CASE WHEN orderHeader.TrangThai = 1 THEN orderHeader.ThanhTien ELSE 0 END), 0)
            AS DoanhThuDaThanhToan,
        (
            SELECT COUNT(*)
            FROM dbo.DanhGias AS review
            WHERE review.NgayDanhGia >= @PreviousMonthStart
              AND review.NgayDanhGia < @CurrentMonthStart
        ) AS TongDanhGia
    FROM dbo.DonHangs AS orderHeader
    WHERE orderHeader.NgayDat >= @PreviousMonthStart
      AND orderHeader.NgayDat < @CurrentMonthStart;

    IF @DryRun = 1
        ROLLBACK TRANSACTION;
    ELSE
        COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
