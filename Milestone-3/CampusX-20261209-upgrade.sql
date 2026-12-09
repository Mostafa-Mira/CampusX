BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209184144_AddProductConditionAndFavorites'
)
BEGIN
    ALTER TABLE [Products] ADD [Condition] int NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209184144_AddProductConditionAndFavorites'
)
BEGIN
    CREATE TABLE [ProductFavorites] (
        [UserId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProductFavorites] PRIMARY KEY ([UserId], [ProductId]),
        CONSTRAINT [FK_ProductFavorites_ApplicationUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [ApplicationUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductFavorites_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209184144_AddProductConditionAndFavorites'
)
BEGIN
    EXEC(N'ALTER TABLE [Products] ADD CONSTRAINT [CK_Products_Condition] CHECK ([Condition] IS NULL OR [Condition] IN (1, 2, 3, 4))');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209184144_AddProductConditionAndFavorites'
)
BEGIN
    CREATE INDEX [IX_ProductFavorites_ProductId] ON [ProductFavorites] ([ProductId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209184144_AddProductConditionAndFavorites'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209184144_AddProductConditionAndFavorites', N'8.0.4');
END;
GO

COMMIT;
GO

