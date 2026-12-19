/* =====================================================================
   7M Pay - Procedures, triggers e segurança (SQL Server)
   Execute depois do 01_schema.sql (ou depois de rodar a API uma vez).
   ===================================================================== */
USE SevenMPay;
GO

-- Se a API criou as tabelas sozinha, garante que a auditoria exista.
IF OBJECT_ID('dbo.AuditoriaCobrancas') IS NULL
BEGIN
    CREATE TABLE dbo.AuditoriaCobrancas (
        Id             BIGINT IDENTITY(1,1) PRIMARY KEY,
        CobrancaId     NVARCHAR(20) NOT NULL,
        StatusAnterior NVARCHAR(20) NOT NULL,
        StatusNovo     NVARCHAR(20) NOT NULL,
        DataHora       DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE INDEX IX_Auditoria_CobrancaId ON dbo.AuditoriaCobrancas(CobrancaId);
END
GO

/* ---------------------------- TRIGGERS ---------------------------- */

-- 1) Auditoria: toda mudança de status é registrada automaticamente.
CREATE OR ALTER TRIGGER dbo.trg_Cobrancas_Auditoria
ON dbo.Cobrancas
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Status)
        INSERT INTO dbo.AuditoriaCobrancas (CobrancaId, StatusAnterior, StatusNovo)
        SELECT i.Id, d.Status, i.Status
        FROM inserted i
        JOIN deleted  d ON d.Id = i.Id
        WHERE i.Status <> d.Status;
END
GO

-- 2) Cobrança nunca é apagada (registro financeiro): só muda de status.
CREATE OR ALTER TRIGGER dbo.trg_Cobrancas_BloqueiaExclusao
ON dbo.Cobrancas
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50001, 'Cobranças não podem ser excluídas. Use o cancelamento.', 1;
END
GO

/* --------------------------- PROCEDURES --------------------------- */

-- Resumo de vendas pagas por forma de pagamento (usado pelo painel).
CREATE OR ALTER PROCEDURE dbo.sp_ResumoVendas
    @Ambiente NVARCHAR(4),
    @De       DATETIME2,
    @Ate      DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Forma,
           COUNT(*)     AS Vendas,
           SUM(Valor)   AS Bruto,
           SUM(Taxa)    AS Taxas,
           SUM(Liquido) AS Liquido
    FROM dbo.Cobrancas
    WHERE Ambiente = @Ambiente
      AND Status   = 'pago'
      AND CriadoEm >= @De AND CriadoEm < @Ate
    GROUP BY Forma;
END
GO

-- Marca como "vencido" o que passou do vencimento (rodar 1x por dia em um job agendado).
CREATE OR ALTER PROCEDURE dbo.sp_MarcarVencidas
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cobrancas
       SET Status = 'vencido'
     WHERE Status = 'aguardando'
       AND Vencimento IS NOT NULL
       AND Vencimento < SYSUTCDATETIME();
    SELECT @@ROWCOUNT AS Atualizadas;
END
GO

-- Estorno com transação: ou grava o estorno E muda o status, ou não faz nada.
CREATE OR ALTER PROCEDURE dbo.sp_RegistrarEstorno
    @CobrancaId NVARCHAR(20),
    @Valor      DECIMAL(18,2),
    @Motivo     NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.Cobrancas WHERE Id = @CobrancaId AND Status = 'pago' AND @Valor <= Valor)
            THROW 50002, 'Cobrança inexistente, não paga ou valor de estorno maior que o valor pago.', 1;

        INSERT INTO dbo.Estornos (CobrancaId, Valor, Motivo) VALUES (@CobrancaId, @Valor, @Motivo);
        UPDATE dbo.Cobrancas SET Status = 'estornado' WHERE Id = @CobrancaId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

/* ---------------------------- SEGURANÇA ---------------------------- */
-- A API deve usar um usuário com o mínimo de permissões (nunca o "sa").
-- Troque a senha abaixo antes de usar. Em produção, guarde-a em um cofre de segredos.
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = 'app_7mpay')
    CREATE LOGIN app_7mpay WITH PASSWORD = 'Troque-Esta-Senha-2026!';
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'app_7mpay')
    CREATE USER app_7mpay FOR LOGIN app_7mpay;
GO
GRANT SELECT, INSERT, UPDATE ON dbo.Cobrancas       TO app_7mpay;
GRANT SELECT, INSERT         ON dbo.Estornos        TO app_7mpay;
GRANT SELECT, INSERT         ON dbo.LinksPagamento  TO app_7mpay;
GRANT SELECT                 ON dbo.ChavesApi       TO app_7mpay;
GRANT SELECT                 ON dbo.Usuarios        TO app_7mpay;
GRANT SELECT                 ON dbo.AuditoriaCobrancas TO app_7mpay;
GRANT EXECUTE ON dbo.sp_ResumoVendas    TO app_7mpay;
GRANT EXECUTE ON dbo.sp_MarcarVencidas  TO app_7mpay;
GRANT EXECUTE ON dbo.sp_RegistrarEstorno TO app_7mpay;
DENY  DELETE ON SCHEMA::dbo TO app_7mpay;        -- ninguém apaga dados pela aplicação
GO
