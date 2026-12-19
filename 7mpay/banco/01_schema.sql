/* =====================================================================
   7M Pay - Modelo físico do banco de dados (SQL Server)
   Execute ESTE script primeiro. Depois execute 02_programacao.sql.
   (Se preferir, rode só a API em modo Development: ela cria as mesmas
   tabelas sozinha. Neste caso, execute apenas o 02_programacao.sql.)
   ===================================================================== */
IF DB_ID('SevenMPay') IS NULL CREATE DATABASE SevenMPay;
GO
USE SevenMPay;
GO

CREATE TABLE dbo.Usuarios (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    Nome       NVARCHAR(100) NOT NULL,
    Email      NVARCHAR(150) NOT NULL,
    SenhaHash  NVARCHAR(200) NOT NULL,          -- PBKDF2: "sal:hash" (nunca a senha pura)
    Ambiente   NVARCHAR(4)   NOT NULL DEFAULT 'test'
);
CREATE UNIQUE INDEX IX_Usuarios_Email ON dbo.Usuarios(Email);

CREATE TABLE dbo.ChavesApi (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    Ambiente  NVARCHAR(4)  NOT NULL,            -- 'test' ou 'live'
    Hash      NVARCHAR(64) NOT NULL,            -- SHA-256 da chave (sk_test_... / sk_live_...)
    Ativa     BIT          NOT NULL DEFAULT 1,
    CriadoEm  DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX IX_ChavesApi_Hash ON dbo.ChavesApi(Hash);

CREATE TABLE dbo.Cobrancas (
    Id             NVARCHAR(20)  NOT NULL PRIMARY KEY,   -- ex.: cob_71c9ax2k
    Valor          DECIMAL(18,2) NOT NULL,
    Forma          NVARCHAR(20)  NOT NULL,
    Parcelas       INT           NULL,
    Status         NVARCHAR(20)  NOT NULL DEFAULT 'aguardando',
    Taxa           DECIMAL(18,2) NOT NULL,
    Liquido        DECIMAL(18,2) NOT NULL,
    Descricao      NVARCHAR(200) NULL,
    ClienteId      NVARCHAR(60)  NULL,
    Vencimento     DATETIME2     NULL,
    PixCopiaECola  NVARCHAR(200) NULL,
    Ambiente       NVARCHAR(4)   NOT NULL,
    CriadoEm       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Cobrancas_Valor  CHECK (Valor > 0),
    CONSTRAINT CK_Cobrancas_Forma  CHECK (Forma IN ('pix','boleto','cartao_debito','cartao_credito')),
    CONSTRAINT CK_Cobrancas_Status CHECK (Status IN ('aguardando','pago','vencido','cancelado','estornado'))
);
CREATE INDEX IX_Cobrancas_Ambiente_Status_CriadoEm ON dbo.Cobrancas(Ambiente, Status, CriadoEm);

CREATE TABLE dbo.Estornos (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    CobrancaId NVARCHAR(20)  NOT NULL REFERENCES dbo.Cobrancas(Id),
    Valor      DECIMAL(18,2) NOT NULL CHECK (Valor > 0),
    Motivo     NVARCHAR(200) NULL,
    CriadoEm   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Estornos_CobrancaId ON dbo.Estornos(CobrancaId);

CREATE TABLE dbo.LinksPagamento (
    Id         NVARCHAR(20)  NOT NULL PRIMARY KEY,   -- ex.: lnk_9f2k1
    Valor      DECIMAL(18,2) NOT NULL CHECK (Valor > 0),
    Descricao  NVARCHAR(200) NULL,
    Formas     NVARCHAR(100) NOT NULL,               -- ex.: 'pix,cartao_credito'
    Url        NVARCHAR(200) NOT NULL,
    Ambiente   NVARCHAR(4)   NOT NULL,
    CriadoEm   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Histórico de mudanças de status (preenchida automaticamente por trigger).
CREATE TABLE dbo.AuditoriaCobrancas (
    Id             BIGINT IDENTITY(1,1) PRIMARY KEY,
    CobrancaId     NVARCHAR(20) NOT NULL,
    StatusAnterior NVARCHAR(20) NOT NULL,
    StatusNovo     NVARCHAR(20) NOT NULL,
    DataHora       DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Auditoria_CobrancaId ON dbo.AuditoriaCobrancas(CobrancaId);
GO
