CREATE DATABASE CUAHANGVLXD COLLATE Vietnamese_CI_AS;
GO
USE CUAHANGVLXD;
GO

/* ============ 1. TẠO BẢNG ============ */
CREATE TABLE NHOMSANPHAM (
    MaNhomSP          varchar(15)    NOT NULL,
    TenNhomSP         nvarchar(255)  NOT NULL,
    ThongTinChiTiet   nvarchar(1000) NULL,
    CONSTRAINT PK_NHOMSANPHAM PRIMARY KEY (MaNhomSP)
);

CREATE TABLE NUOCSANXUAT (
    MaNuocSX          varchar(15)    NOT NULL,
    TenNuocSX         nvarchar(155)  NOT NULL,
    CONSTRAINT PK_NUOCSANXUAT PRIMARY KEY (MaNuocSX)
);

CREATE TABLE THUONGHIEU (
    MaThuongHieu      varchar(15)    NOT NULL,
    MaNuocSX          varchar(15)    NOT NULL,
    TenThuongHieu     nvarchar(100)  NOT NULL,
    Logo              nvarchar(255)  NULL,
    CONSTRAINT PK_THUONGHIEU PRIMARY KEY (MaThuongHieu)
);

CREATE TABLE SANPHAM (
    MaSP              varchar(15)    NOT NULL,
    MaNhomSP          varchar(15)    NOT NULL,
    MaThuongHieu      varchar(15)    NOT NULL,
    TenSP             nvarchar(255)  NOT NULL,
    DonViTinh         nvarchar(50)   NOT NULL,
    SoLuongTon        int            NOT NULL CONSTRAINT DF_SANPHAM_SoLuongTon DEFAULT 0,
    GiaBan            decimal(15,2)  NOT NULL,
    MoTa              nvarchar(255)  NULL,
    HinhAnh           nvarchar(255)  NULL,
    CONSTRAINT PK_SANPHAM PRIMARY KEY (MaSP),
    CONSTRAINT CK_SANPHAM_SoLuongTon CHECK (SoLuongTon >= 0),
    CONSTRAINT CK_SANPHAM_GiaBan     CHECK (GiaBan >= 0)
);

CREATE TABLE KHACHHANG (
    MaKhachHang       varchar(15)    NOT NULL,
    TenDangNhap       varchar(50)    NOT NULL,
    MatKhau           varchar(255)   NOT NULL,
    HoVaTen           nvarchar(155)  NOT NULL,
    SoDienThoai       varchar(15)    NOT NULL,
    DiaChi            nvarchar(155)  NOT NULL,
    TrangThai         nvarchar(50)   NULL,
    CONSTRAINT PK_KHACHHANG PRIMARY KEY (MaKhachHang),
    CONSTRAINT UQ_KHACHHANG_TenDangNhap UNIQUE (TenDangNhap)
);

CREATE TABLE NHANVIEN (
    MaNhanVien        varchar(15)    NOT NULL,
    TenDangNhap       varchar(50)    NOT NULL,
    MatKhau           varchar(255)   NOT NULL,
    TenNhanVien       nvarchar(155)  NOT NULL,
    SoDienThoai       varchar(15)    NULL,
    DiaChiNV          nvarchar(255)  NULL,
    VaiTro            nvarchar(155)  NOT NULL,
    TrangThai         nvarchar(50)   NULL,
    CONSTRAINT PK_NHANVIEN PRIMARY KEY (MaNhanVien),
    CONSTRAINT UQ_NHANVIEN_TenDangNhap UNIQUE (TenDangNhap)
);

CREATE TABLE DUAN (
    MaDuAn            varchar(15)    NOT NULL,
    MaKhachHang       varchar(15)    NOT NULL,
    MaNhanVien        varchar(15)    NULL,
    TenDuAn           nvarchar(255)  NOT NULL,
    LoaiDuAn          nvarchar(255)  NULL,
    DiaChiDuAn        nvarchar(255)  NOT NULL,
    NgayLap           datetime       NOT NULL CONSTRAINT DF_DUAN_NgayLap DEFAULT GETDATE(),
    NgayBatDau        datetime       NULL,
    NgayKetThuc       datetime       NULL,
    TrangThai         nvarchar(50)   NOT NULL,
    MoTa              nvarchar(255)  NULL,
    CONSTRAINT PK_DUAN PRIMARY KEY (MaDuAn),
    CONSTRAINT CK_DUAN_Ngay CHECK (NgayKetThuc IS NULL OR NgayBatDau IS NULL OR NgayKetThuc >= NgayBatDau)
);

CREATE TABLE Chi_Tiet_Du_An (
    MaDuAn            varchar(15)    NOT NULL,
    MaSP              varchar(15)    NOT NULL,
    SoLuongBan        int            NULL,
    DonGiaBan         decimal(15,2)  NULL,
    CONSTRAINT PK_CHI_TIET_DU_AN PRIMARY KEY (MaDuAn, MaSP),
    CONSTRAINT CK_CTDA_SoLuongBan CHECK (SoLuongBan > 0),
    CONSTRAINT CK_CTDA_DonGiaBan  CHECK (DonGiaBan >= 0)
);

CREATE TABLE THANHTOAN (
    MaThanhToan       varchar(15)    NOT NULL,
    MaDuAn            varchar(15)    NOT NULL,
    PhuongThuc        nvarchar(50)   NOT NULL,
    SoTien            decimal(15,2)  NOT NULL,
    NgayThanhToan     datetime       NOT NULL CONSTRAINT DF_THANHTOAN_Ngay DEFAULT GETDATE(),
    TrangThai         nvarchar(50)   NULL,
    CONSTRAINT PK_THANHTOAN PRIMARY KEY (MaThanhToan),
    CONSTRAINT CK_THANHTOAN_SoTien CHECK (SoTien > 0)
);

CREATE TABLE GIAOHANG (
    MaGiaoHang        varchar(15)    NOT NULL,
    MaDuAn            varchar(15)    NOT NULL,
    NgayGiaoDuKien    datetime       NOT NULL,
    NgayGiaoThucTe    datetime       NULL,
    TrangThaiGiaoHang nvarchar(50)   NOT NULL,
    CONSTRAINT PK_GIAOHANG PRIMARY KEY (MaGiaoHang)
);

CREATE TABLE Chi_Tiet_Giao_Hang (
    MaGiaoHang        varchar(15)    NOT NULL,
    MaSP              varchar(15)    NOT NULL,
    SoLuongGiao       int            NULL,
    CONSTRAINT PK_CHI_TIET_GIAO_HANG PRIMARY KEY (MaGiaoHang, MaSP),
    CONSTRAINT CK_CTGH_SoLuongGiao CHECK (SoLuongGiao > 0)
);

CREATE TABLE Gio_Hang (
    MaSP              varchar(15)    NOT NULL,
    MaKhachHang       varchar(15)    NOT NULL,
    SoLuong           int            NULL,
    NgayThem          datetime       NULL CONSTRAINT DF_GIO_HANG_NgayThem DEFAULT GETDATE(),
    CONSTRAINT PK_GIO_HANG PRIMARY KEY (MaSP, MaKhachHang),
    CONSTRAINT CK_GIO_HANG_SoLuong CHECK (SoLuong > 0)
);
GO

/* ============ 2. KHÓA NGOẠI ============ */
ALTER TABLE SANPHAM ADD
    CONSTRAINT FK_SANPHAM_BAO_GOM_NHOMSANPHAM         FOREIGN KEY (MaNhomSP)     REFERENCES NHOMSANPHAM (MaNhomSP),
    CONSTRAINT FK_SANPHAM_MANG_THUONG_HIEU_THUONGHIEU FOREIGN KEY (MaThuongHieu) REFERENCES THUONGHIEU (MaThuongHieu);

ALTER TABLE THUONGHIEU ADD
    CONSTRAINT FK_THUONGHIEU_SAN_XUAT_TAI_NUOCSANXUAT FOREIGN KEY (MaNuocSX)     REFERENCES NUOCSANXUAT (MaNuocSX);

ALTER TABLE DUAN ADD
    CONSTRAINT FK_DUAN_LAM_CHU_DAU_TU_KHACHHANG       FOREIGN KEY (MaKhachHang)  REFERENCES KHACHHANG (MaKhachHang),
    CONSTRAINT FK_DUAN_LAP_NHANVIEN                   FOREIGN KEY (MaNhanVien)   REFERENCES NHANVIEN (MaNhanVien);

ALTER TABLE GIAOHANG ADD
    CONSTRAINT FK_GIAOHANG_CHIA_DOT_GIAO_DUAN         FOREIGN KEY (MaDuAn)       REFERENCES DUAN (MaDuAn);

ALTER TABLE THANHTOAN ADD
    CONSTRAINT FK_THANHTOAN_THANH_TOAN_DUAN           FOREIGN KEY (MaDuAn)       REFERENCES DUAN (MaDuAn);

ALTER TABLE Chi_Tiet_Du_An ADD
    CONSTRAINT FK_CTDA_CHI_TIET_DU_AN_DUAN            FOREIGN KEY (MaDuAn)       REFERENCES DUAN (MaDuAn),
    CONSTRAINT FK_CTDA_CHI_TIET_DU_AN2_SANPHAM        FOREIGN KEY (MaSP)         REFERENCES SANPHAM (MaSP);

ALTER TABLE Chi_Tiet_Giao_Hang ADD
    CONSTRAINT FK_CTGH_CHI_TIET_GIAO_HANG_GIAOHANG    FOREIGN KEY (MaGiaoHang)   REFERENCES GIAOHANG (MaGiaoHang),
    CONSTRAINT FK_CTGH_CHI_TIET_GIAO_HANG2_SANPHAM    FOREIGN KEY (MaSP)         REFERENCES SANPHAM (MaSP);

ALTER TABLE Gio_Hang ADD
    CONSTRAINT FK_GIO_HANG_GIO_HANG_SANPHAM           FOREIGN KEY (MaSP)         REFERENCES SANPHAM (MaSP),
    CONSTRAINT FK_GIO_HANG_GIO_HANG2_KHACHHANG        FOREIGN KEY (MaKhachHang)  REFERENCES KHACHHANG (MaKhachHang);
GO

/* ============ 3. CHỈ MỤC (tên theo PDM) ============ */
CREATE INDEX Bao_Gom_FK             ON SANPHAM (MaNhomSP);
CREATE INDEX Mang_Thuong_Hieu_FK    ON SANPHAM (MaThuongHieu);
CREATE INDEX San_Xuat_Tai_FK        ON THUONGHIEU (MaNuocSX);
CREATE INDEX Lam_Chu_Dau_Tu_FK      ON DUAN (MaKhachHang);
CREATE INDEX Lap_FK                 ON DUAN (MaNhanVien);
CREATE INDEX Chia_Dot_Giao_FK       ON GIAOHANG (MaDuAn);
CREATE INDEX Thanh_Toan_FK          ON THANHTOAN (MaDuAn);
CREATE INDEX Chi_Tiet_Du_An_FK      ON Chi_Tiet_Du_An (MaDuAn);
CREATE INDEX Chi_Tiet_Du_An2_FK     ON Chi_Tiet_Du_An (MaSP);
CREATE INDEX Chi_Tiet_Giao_Hang_FK  ON Chi_Tiet_Giao_Hang (MaGiaoHang);
CREATE INDEX Chi_Tiet_Giao_Hang2_FK ON Chi_Tiet_Giao_Hang (MaSP);
CREATE INDEX Gio_Hang_FK            ON Gio_Hang (MaSP);
CREATE INDEX Gio_Hang2_FK           ON Gio_Hang (MaKhachHang);
GO