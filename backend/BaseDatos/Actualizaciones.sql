-- =============================================================
-- ACTUALIZACIONES INCREMENTALES (se ejecuta en CADA inicio de la API)
-- Todo debe ser idempotente: si ya se aplico, no hace nada.
-- =============================================================

-- ===== Fase 2: anunciantes (propietarios particulares y agentes independientes) =====
IF COL_LENGTH('Trabajadores', 'Nit') IS NULL
    ALTER TABLE Trabajadores ADD Nit NVARCHAR(20) NULL;
GO
IF COL_LENGTH('Trabajadores', 'Verificado') IS NULL
    ALTER TABLE Trabajadores ADD Verificado BIT NOT NULL CONSTRAINT DF_Trabajadores_Verificado DEFAULT 0;
GO
IF COL_LENGTH('Trabajadores', 'FechaVerificacion') IS NULL
    ALTER TABLE Trabajadores ADD FechaVerificacion DATETIME NULL;
GO
IF COL_LENGTH('Trabajadores', 'ObservacionVerificacion') IS NULL
    ALTER TABLE Trabajadores ADD ObservacionVerificacion NVARCHAR(300) NULL;
GO

-- Numero de folio real (Derechos Reales) que declara el anunciante
IF COL_LENGTH('Propiedades', 'FolioReal') IS NULL
    ALTER TABLE Propiedades ADD FolioReal NVARCHAR(50) NULL;
GO

-- ===== Fase 2: suscripciones a planes (pago informado por el anunciante, aprobado por el admin) =====
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'Suscripciones') AND type = 'U')
BEGIN
    CREATE TABLE Suscripciones (
        Id INT IDENTITY(1,1) NOT NULL,
        IdTrabajador INT NOT NULL,
        IdPlan INT NOT NULL,
        Estado NVARCHAR(20) NOT NULL,          -- Pendiente | Activa | Rechazada | Reemplazada
        MontoBs DECIMAL(10,2) NOT NULL,
        MetodoPago NVARCHAR(20) NOT NULL,      -- QR | Transferencia
        ReferenciaPago NVARCHAR(100) NOT NULL,
        NumeroFactura NVARCHAR(50) NULL,
        Observacion NVARCHAR(300) NULL,
        FechaSolicitud DATETIME NOT NULL DEFAULT GETDATE(),
        FechaInicio DATETIME NULL,
        FechaFin DATETIME NULL,
        CONSTRAINT PK_Suscripciones PRIMARY KEY (Id),
        CONSTRAINT FK_Suscripciones_Trabajadores FOREIGN KEY (IdTrabajador) REFERENCES Trabajadores(Id),
        CONSTRAINT FK_Suscripciones_Planes FOREIGN KEY (IdPlan) REFERENCES Planes(Id)
    );
END
GO

-- ===== Fase 3: documentos de las propiedades (archivos privados, se muestran con marca de agua) =====
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'Documentos') AND type = 'U')
BEGIN
    CREATE TABLE Documentos (
        Id INT IDENTITY(1,1) NOT NULL,
        IdPropiedad INT NOT NULL,
        Tipo NVARCHAR(20) NOT NULL,             -- FolioReal | Titulo | Plano | Impuestos | Autorizacion | Otro
        Archivo NVARCHAR(100) NOT NULL,         -- nombre interno (guid), fuera de wwwroot
        NombreOriginal NVARCHAR(200) NOT NULL,
        TamanoBytes BIGINT NOT NULL,
        Estado NVARCHAR(20) NOT NULL DEFAULT 'Pendiente',   -- Pendiente | Aprobado | Rechazado
        Observacion NVARCHAR(300) NULL,
        FechaSubida DATETIME NOT NULL DEFAULT GETDATE(),
        FechaRevision DATETIME NULL,
        CONSTRAINT PK_Documentos PRIMARY KEY (Id),
        CONSTRAINT FK_Documentos_Propiedades FOREIGN KEY (IdPropiedad) REFERENCES Propiedades(Id) ON DELETE CASCADE
    );
END
GO

-- Motivo de suspension de una cuenta de anunciante
IF COL_LENGTH('Trabajadores', 'MotivoSuspension') IS NULL
    ALTER TABLE Trabajadores ADD MotivoSuspension NVARCHAR(300) NULL;
GO
-- Motivo cuando el admin retira un aviso (moderacion)
IF COL_LENGTH('Propiedades', 'MotivoRetiro') IS NULL
    ALTER TABLE Propiedades ADD MotivoRetiro NVARCHAR(300) NULL;
GO

-- ===== Fase 4: procedimiento de verificacion =====
-- Documentos de CUENTA (CI) no pertenecen a una propiedad: IdPropiedad pasa a ser opcional y se agrega el dueño
IF COLUMNPROPERTY(OBJECT_ID('Documentos'), 'IdPropiedad', 'AllowsNull') = 0
    ALTER TABLE Documentos ALTER COLUMN IdPropiedad INT NULL;
GO
IF COL_LENGTH('Documentos', 'IdTrabajador') IS NULL
    ALTER TABLE Documentos ADD IdTrabajador INT NULL CONSTRAINT FK_Documentos_Trabajadores REFERENCES Trabajadores(Id);
GO
UPDATE D SET IdTrabajador = P.IdTrabajador
FROM Documentos D JOIN Propiedades P ON P.Id = D.IdPropiedad
WHERE D.IdTrabajador IS NULL;
GO
IF COL_LENGTH('Documentos', 'ChecksCumplidos') IS NULL
    ALTER TABLE Documentos ADD ChecksCumplidos NVARCHAR(500) NULL;
GO
IF COL_LENGTH('Documentos', 'RevisadoPor') IS NULL
    ALTER TABLE Documentos ADD RevisadoPor NVARCHAR(50) NULL;
GO

-- Estado de los pasos MANUALES de la verificacion (los automaticos se calculan con los documentos)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VerificacionPasos') AND type = 'U')
BEGIN
    CREATE TABLE VerificacionPasos (
        IdTrabajador INT NOT NULL,
        Codigo NVARCHAR(20) NOT NULL,
        Estado NVARCHAR(20) NOT NULL,
        Nota NVARCHAR(500) NULL,
        RevisadoPor NVARCHAR(50) NOT NULL,
        Fecha DATETIME NOT NULL,
        CONSTRAINT PK_VerificacionPasos PRIMARY KEY (IdTrabajador, Codigo),
        CONSTRAINT FK_VerificacionPasos_Trabajadores FOREIGN KEY (IdTrabajador) REFERENCES Trabajadores(Id)
    );
END
GO

-- Historial de auditoria: quien hizo que y cuando
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'VerificacionEventos') AND type = 'U')
BEGIN
    CREATE TABLE VerificacionEventos (
        Id INT IDENTITY(1,1) NOT NULL,
        IdTrabajador INT NOT NULL,
        Accion NVARCHAR(60) NOT NULL,
        Detalle NVARCHAR(500) NULL,
        Usuario NVARCHAR(50) NOT NULL,
        Fecha DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT PK_VerificacionEventos PRIMARY KEY (Id),
        CONSTRAINT FK_VerificacionEventos_Trabajadores FOREIGN KEY (IdTrabajador) REFERENCES Trabajadores(Id)
    );
END
GO
