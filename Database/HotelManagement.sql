-- SQL Server schema generated from HotelDbContext. No demo data is included.
CREATE TABLE [KhachHang] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(120) NOT NULL,
    [Phone] nvarchar(20) NOT NULL,
    [Email] nvarchar(160) NULL,
    [IdentityNumber] nvarchar(20) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_KhachHang] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [LoaiDichVu] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_LoaiDichVu] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [LoaiPhong] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(30) NOT NULL,
    [Badge] nvarchar(60) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [VietnameseTitle] nvarchar(120) NOT NULL,
    [FloorRange] nvarchar(40) NOT NULL,
    [DisplayOrder] int NOT NULL,
    [DefaultAreaSqm] int NOT NULL,
    [MaxGuests] int NOT NULL,
    [CapacityText] nvarchar(80) NOT NULL,
    [BedConfig] nvarchar(180) NOT NULL,
    [ViewDescription] nvarchar(300) NOT NULL,
    [BasePricePerNight] decimal(18,2) NOT NULL,
    [PriceRangeText] nvarchar(80) NOT NULL,
    [HighlightsText] nvarchar(max) NOT NULL,
    [TotalRooms] int NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_LoaiPhong] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [NhanVien] (
    [Id] int NOT NULL IDENTITY,
    [EmployeeCode] nvarchar(20) NOT NULL,
    [FullName] nvarchar(120) NOT NULL,
    [Gender] nvarchar(15) NOT NULL,
    [DateOfBirth] datetime2 NULL,
    [Phone] nvarchar(20) NOT NULL,
    [Email] nvarchar(160) NULL,
    [IdentityNumber] nvarchar(20) NULL,
    [Department] nvarchar(80) NOT NULL,
    [Position] nvarchar(80) NOT NULL,
    [HireDate] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Address] nvarchar(250) NULL,
    [Note] nvarchar(400) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_NhanVien] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Quyen] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(60) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Module] nvarchar(60) NOT NULL,
    [Description] nvarchar(300) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Quyen] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [TienNghi] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(255) NULL,
    CONSTRAINT [PK_TienNghi] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [VaiTro] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(50) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(300) NULL,
    [IsSystem] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_VaiTro] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [DatPhong] (
    [Id] int NOT NULL IDENTITY,
    [BookingCode] nvarchar(24) NOT NULL,
    [CustomerId] int NOT NULL,
    [CheckIn] datetime2 NOT NULL,
    [CheckOut] datetime2 NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Note] nvarchar(max) NULL,
    CONSTRAINT [PK_DatPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DatPhong_KhachHang_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [KhachHang] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [DichVu] (
    [Id] int NOT NULL IDENTITY,
    [CategoryId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [Unit] nvarchar(40) NOT NULL,
    [Description] nvarchar(400) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_DichVu] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DichVu_LoaiDichVu_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [LoaiDichVu] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Phong] (
    [Id] int NOT NULL IDENTITY,
    [RoomNumber] nvarchar(8) NOT NULL,
    [Floor] int NOT NULL,
    [RoomTypeId] int NOT NULL,
    [IsFamilyRoom] bit NOT NULL,
    [AreaSqm] int NOT NULL,
    [CapacityText] nvarchar(80) NOT NULL,
    [MaxGuests] int NOT NULL,
    [BedroomCount] int NOT NULL,
    [BedCount] int NOT NULL,
    [BathroomCount] int NOT NULL,
    [HasKitchen] bit NOT NULL,
    [HasTV] bit NOT NULL,
    [HasWashingMachine] bit NOT NULL,
    [HasRangeHood] bit NOT NULL,
    [BedConfig] nvarchar(180) NOT NULL,
    [ViewDescription] nvarchar(300) NOT NULL,
    [VisualTheme] nvarchar(40) NOT NULL,
    [IconClass] nvarchar(40) NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Phong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Phong_LoaiPhong_RoomTypeId] FOREIGN KEY ([RoomTypeId]) REFERENCES [LoaiPhong] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [TienNghiLoaiPhong] (
    [RoomTypeId] int NOT NULL,
    [AmenityId] int NOT NULL,
    [Quantity] int NOT NULL DEFAULT 1,
    CONSTRAINT [PK_TienNghiLoaiPhong] PRIMARY KEY ([RoomTypeId], [AmenityId]),
    CONSTRAINT [FK_TienNghiLoaiPhong_LoaiPhong_RoomTypeId] FOREIGN KEY ([RoomTypeId]) REFERENCES [LoaiPhong] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TienNghiLoaiPhong_TienNghi_AmenityId] FOREIGN KEY ([AmenityId]) REFERENCES [TienNghi] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [PhanQuyen] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [PermissionId] int NOT NULL,
    [GrantedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_PhanQuyen] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PhanQuyen_Quyen_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Quyen] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_PhanQuyen_VaiTro_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [VaiTro] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [TaiKhoan] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(50) NOT NULL,
    [PasswordHash] nvarchar(256) NOT NULL,
    [DisplayName] nvarchar(120) NOT NULL,
    [Email] nvarchar(160) NULL,
    [RoleId] int NOT NULL,
    [EmployeeId] int NULL,
    [CustomerId] int NULL,
    [IsActive] bit NOT NULL,
    [LastLoginAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_TaiKhoan] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TaiKhoan_KhachHang_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [KhachHang] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_TaiKhoan_NhanVien_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [NhanVien] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_TaiKhoan_VaiTro_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [VaiTro] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [ChiTietDatPhong] (
    [Id] int NOT NULL IDENTITY,
    [BookingId] int NOT NULL,
    [RoomNumber] int NOT NULL,
    [RoomType] nvarchar(40) NOT NULL,
    [PricePerNight] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_ChiTietDatPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChiTietDatPhong_DatPhong_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [DatPhong] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [LuuTru] (
    [Id] int NOT NULL IDENTITY,
    [StayCode] nvarchar(24) NOT NULL,
    [BookingId] int NULL,
    [BookingCode] nvarchar(24) NULL,
    [CustomerId] int NULL,
    [PrimaryGuestName] nvarchar(120) NOT NULL,
    [PrimaryGuestPhone] nvarchar(20) NOT NULL,
    [PrimaryGuestEmail] nvarchar(160) NULL,
    [RoomNumber] int NOT NULL,
    [RoomType] nvarchar(40) NOT NULL,
    [PricePerNight] decimal(18,2) NOT NULL,
    [ActualCheckIn] datetime2 NOT NULL,
    [ExpectedCheckOut] datetime2 NOT NULL,
    [ActualCheckOut] datetime2 NULL,
    [CleaningUntil] datetime2 NULL,
    [Status] nvarchar(20) NOT NULL,
    [Note] nvarchar(500) NULL,
    CONSTRAINT [PK_LuuTru] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LuuTru_DatPhong_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [DatPhong] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_LuuTru_KhachHang_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [KhachHang] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [AnhPhong] (
    [Id] int NOT NULL IDENTITY,
    [RoomId] int NOT NULL,
    [ImageUrl] nvarchar(600) NOT NULL,
    [AltText] nvarchar(160) NOT NULL,
    [SortOrder] int NOT NULL,
    CONSTRAINT [PK_AnhPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AnhPhong_Phong_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Phong] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [BaoTriPhong] (
    [Id] int NOT NULL IDENTITY,
    [RoomId] int NOT NULL,
    [EmployeeId] int NULL,
    [MaintenanceType] nvarchar(50) NOT NULL,
    [StartedAt] datetime2 NOT NULL,
    [EndedAt] datetime2 NULL,
    [Cost] decimal(18,2) NULL,
    [Description] nvarchar(500) NULL,
    [Status] nvarchar(30) NOT NULL,
    CONSTRAINT [PK_BaoTriPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BaoTriPhong_NhanVien_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [NhanVien] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_BaoTriPhong_Phong_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Phong] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [GiaPhong] (
    [Id] int NOT NULL IDENTITY,
    [RoomId] int NOT NULL,
    [RateName] nvarchar(80) NOT NULL,
    [IsSeasonal] bit NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [IncreasePercent] decimal(5,2) NOT NULL,
    [PricePerNight] decimal(18,2) NOT NULL,
    [PriceRangeText] nvarchar(80) NOT NULL,
    [EffectiveFrom] datetime2 NOT NULL,
    [EffectiveTo] datetime2 NULL,
    CONSTRAINT [PK_GiaPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_GiaPhong_Phong_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Phong] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [VatDungPhong] (
    [Id] int NOT NULL IDENTITY,
    [RoomId] int NOT NULL,
    [Category] nvarchar(80) NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Quantity] int NOT NULL,
    [IsEssential] bit NOT NULL,
    [Status] nvarchar(30) NOT NULL DEFAULT N'Đã trang bị',
    [Unit] nvarchar(30) NOT NULL,
    [NeedsMaintenance] bit NOT NULL,
    CONSTRAINT [PK_VatDungPhong] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_VatDungPhong_Phong_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Phong] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [YeuCauHoTro] (
    [Id] int NOT NULL IDENTITY,
    [AccountId] int NOT NULL,
    [BookingId] int NOT NULL,
    [BookingCode] nvarchar(24) NOT NULL,
    [CustomerName] nvarchar(120) NOT NULL,
    [CustomerPhone] nvarchar(20) NOT NULL,
    [CurrentCheckIn] datetime2 NOT NULL,
    [CurrentCheckOut] datetime2 NOT NULL,
    [RequestedCheckIn] datetime2 NULL,
    [RequestedCheckOut] datetime2 NULL,
    [Message] nvarchar(1000) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [StaffReply] nvarchar(1000) NULL,
    [HandledBy] nvarchar(120) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_YeuCauHoTro] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_YeuCauHoTro_DatPhong_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [DatPhong] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_YeuCauHoTro_TaiKhoan_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [TaiKhoan] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [DanhGia] (
    [Id] int NOT NULL IDENTITY,
    [StayId] int NULL,
    [StayCode] nvarchar(24) NOT NULL,
    [CustomerName] nvarchar(120) NOT NULL,
    [CustomerPhone] nvarchar(20) NULL,
    [RoomNumber] int NULL,
    [RoomRating] int NOT NULL,
    [ServiceRating] int NOT NULL,
    [OverallRating] int NOT NULL,
    [Comment] nvarchar(1000) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [AdminReply] nvarchar(500) NULL,
    [RepliedAt] datetime2 NULL,
    CONSTRAINT [PK_DanhGia] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DanhGia_LuuTru_StayId] FOREIGN KEY ([StayId]) REFERENCES [LuuTru] ([Id]) ON DELETE SET NULL
);
GO


CREATE TABLE [HoaDon] (
    [Id] int NOT NULL IDENTITY,
    [InvoiceCode] nvarchar(24) NOT NULL,
    [StayId] int NULL,
    [BookingId] int NULL,
    [StayCode] nvarchar(24) NOT NULL,
    [CustomerName] nvarchar(120) NOT NULL,
    [CustomerPhone] nvarchar(20) NOT NULL,
    [RoomNumber] int NOT NULL,
    [RoomType] nvarchar(40) NOT NULL,
    [Nights] int NOT NULL,
    [RoomCharge] decimal(18,2) NOT NULL,
    [ServiceCharge] decimal(18,2) NOT NULL,
    [Discount] decimal(18,2) NOT NULL,
    [Tax] decimal(18,2) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [PaidAt] datetime2 NULL,
    [Note] nvarchar(500) NULL,
    CONSTRAINT [PK_HoaDon] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HoaDon_DatPhong_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [DatPhong] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_HoaDon_LuuTru_StayId] FOREIGN KEY ([StayId]) REFERENCES [LuuTru] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [KhachLuuTru] (
    [Id] int NOT NULL IDENTITY,
    [StayId] int NOT NULL,
    [FullName] nvarchar(120) NOT NULL,
    [IdentityNumber] nvarchar(30) NOT NULL,
    [Phone] nvarchar(20) NULL,
    [DateOfBirth] datetime2 NULL,
    [Relationship] nvarchar(60) NULL,
    [IsPrimaryGuest] bit NOT NULL,
    [Note] nvarchar(250) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_KhachLuuTru] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_KhachLuuTru_LuuTru_StayId] FOREIGN KEY ([StayId]) REFERENCES [LuuTru] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [SuDungDichVu] (
    [Id] int NOT NULL IDENTITY,
    [StayId] int NOT NULL,
    [ServiceItemId] int NOT NULL,
    [ServiceName] nvarchar(120) NOT NULL,
    [Unit] nvarchar(40) NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [TotalPrice] decimal(18,2) NOT NULL,
    [UsedAt] datetime2 NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [Note] nvarchar(300) NULL,
    CONSTRAINT [PK_SuDungDichVu] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SuDungDichVu_DichVu_ServiceItemId] FOREIGN KEY ([ServiceItemId]) REFERENCES [DichVu] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SuDungDichVu_LuuTru_StayId] FOREIGN KEY ([StayId]) REFERENCES [LuuTru] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [ChiTietHoaDon] (
    [Id] int NOT NULL IDENTITY,
    [InvoiceId] int NOT NULL,
    [StayId] int NOT NULL,
    [RoomCharge] decimal(18,2) NOT NULL,
    [ServiceCharge] decimal(18,2) NOT NULL,
    [Surcharge] decimal(18,2) NOT NULL,
    [Discount] decimal(18,2) NOT NULL,
    [TaxRate] decimal(5,2) NOT NULL,
    [Tax] decimal(18,2) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [DepositApplied] decimal(18,2) NOT NULL,
    [AmountDue] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_ChiTietHoaDon] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChiTietHoaDon_HoaDon_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [HoaDon] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ChiTietHoaDon_LuuTru_StayId] FOREIGN KEY ([StayId]) REFERENCES [LuuTru] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [ThanhToan] (
    [Id] int NOT NULL IDENTITY,
    [PaymentCode] nvarchar(24) NOT NULL,
    [InvoiceId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Method] nvarchar(30) NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [PaidAt] datetime2 NOT NULL,
    [TransactionRef] nvarchar(100) NULL,
    [Note] nvarchar(300) NULL,
    CONSTRAINT [PK_ThanhToan] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ThanhToan_HoaDon_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [HoaDon] ([Id]) ON DELETE CASCADE
);
GO


CREATE INDEX [IX_AnhPhong_RoomId_SortOrder] ON [AnhPhong] ([RoomId], [SortOrder]);
GO


CREATE INDEX [IX_BaoTriPhong_EmployeeId] ON [BaoTriPhong] ([EmployeeId]);
GO


CREATE INDEX [IX_BaoTriPhong_RoomId_Status_StartedAt] ON [BaoTriPhong] ([RoomId], [Status], [StartedAt]);
GO


CREATE INDEX [IX_ChiTietDatPhong_BookingId] ON [ChiTietDatPhong] ([BookingId]);
GO


CREATE UNIQUE INDEX [IX_ChiTietHoaDon_InvoiceId] ON [ChiTietHoaDon] ([InvoiceId]);
GO


CREATE UNIQUE INDEX [IX_ChiTietHoaDon_StayId] ON [ChiTietHoaDon] ([StayId]);
GO


CREATE INDEX [IX_DanhGia_StayId] ON [DanhGia] ([StayId]);
GO


CREATE UNIQUE INDEX [IX_DatPhong_BookingCode] ON [DatPhong] ([BookingCode]);
GO


CREATE INDEX [IX_DatPhong_CustomerId] ON [DatPhong] ([CustomerId]);
GO


CREATE INDEX [IX_DichVu_CategoryId] ON [DichVu] ([CategoryId]);
GO


CREATE INDEX [IX_GiaPhong_RoomId_EffectiveFrom] ON [GiaPhong] ([RoomId], [EffectiveFrom]);
GO


CREATE UNIQUE INDEX [IX_HoaDon_BookingId] ON [HoaDon] ([BookingId]) WHERE [BookingId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_HoaDon_InvoiceCode] ON [HoaDon] ([InvoiceCode]);
GO


CREATE INDEX [IX_HoaDon_StayId] ON [HoaDon] ([StayId]);
GO


CREATE INDEX [IX_KhachLuuTru_StayId] ON [KhachLuuTru] ([StayId]);
GO


CREATE UNIQUE INDEX [IX_LoaiDichVu_Name] ON [LoaiDichVu] ([Name]);
GO


CREATE UNIQUE INDEX [IX_LoaiPhong_Code] ON [LoaiPhong] ([Code]);
GO


CREATE INDEX [IX_LuuTru_BookingId] ON [LuuTru] ([BookingId]);
GO


CREATE INDEX [IX_LuuTru_CustomerId] ON [LuuTru] ([CustomerId]);
GO


CREATE UNIQUE INDEX [IX_LuuTru_StayCode] ON [LuuTru] ([StayCode]);
GO


CREATE UNIQUE INDEX [IX_NhanVien_EmployeeCode] ON [NhanVien] ([EmployeeCode]);
GO


CREATE INDEX [IX_NhanVien_Phone] ON [NhanVien] ([Phone]);
GO


CREATE INDEX [IX_PhanQuyen_PermissionId] ON [PhanQuyen] ([PermissionId]);
GO


CREATE UNIQUE INDEX [IX_PhanQuyen_RoleId_PermissionId] ON [PhanQuyen] ([RoleId], [PermissionId]);
GO


CREATE UNIQUE INDEX [IX_Phong_RoomNumber] ON [Phong] ([RoomNumber]);
GO


CREATE INDEX [IX_Phong_RoomTypeId] ON [Phong] ([RoomTypeId]);
GO


CREATE UNIQUE INDEX [IX_Quyen_Code] ON [Quyen] ([Code]);
GO


CREATE INDEX [IX_SuDungDichVu_ServiceItemId] ON [SuDungDichVu] ([ServiceItemId]);
GO


CREATE INDEX [IX_SuDungDichVu_StayId] ON [SuDungDichVu] ([StayId]);
GO


CREATE UNIQUE INDEX [IX_TaiKhoan_CustomerId] ON [TaiKhoan] ([CustomerId]) WHERE [CustomerId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_TaiKhoan_EmployeeId] ON [TaiKhoan] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL;
GO


CREATE INDEX [IX_TaiKhoan_RoleId] ON [TaiKhoan] ([RoleId]);
GO


CREATE UNIQUE INDEX [IX_TaiKhoan_Username] ON [TaiKhoan] ([Username]);
GO


CREATE INDEX [IX_ThanhToan_InvoiceId] ON [ThanhToan] ([InvoiceId]);
GO


CREATE UNIQUE INDEX [IX_ThanhToan_PaymentCode] ON [ThanhToan] ([PaymentCode]);
GO


CREATE UNIQUE INDEX [IX_TienNghi_Name] ON [TienNghi] ([Name]);
GO


CREATE INDEX [IX_TienNghiLoaiPhong_AmenityId] ON [TienNghiLoaiPhong] ([AmenityId]);
GO


CREATE UNIQUE INDEX [IX_VaiTro_Code] ON [VaiTro] ([Code]);
GO


CREATE UNIQUE INDEX [IX_VaiTro_Name] ON [VaiTro] ([Name]);
GO


CREATE INDEX [IX_VatDungPhong_RoomId] ON [VatDungPhong] ([RoomId]);
GO


CREATE INDEX [IX_YeuCauHoTro_AccountId] ON [YeuCauHoTro] ([AccountId]);
GO


CREATE INDEX [IX_YeuCauHoTro_BookingId] ON [YeuCauHoTro] ([BookingId]);
GO


