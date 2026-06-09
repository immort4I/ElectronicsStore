using System;
using System.Data.SQLite;

class Program
{
    static void Main()
    {
        string connectionString = "Data Source=electronics.db;Version=3;";

        using (SQLiteConnection connection = new SQLiteConnection(connectionString))
        {
            connection.Open();

            CreateTables(connection);
            CreateViews(connection);
            CreateTriggers(connection);

            InsertTestData(connection);

            AddOrder(connection);

            ShowLogs(connection);

            ExpireWarranty(connection);

            ShowOrders(connection);

            connection.Close();
        }

        Console.WriteLine("\nНажмите любую клавишу...");
        Console.ReadKey();
    }

    static void CreateTables(SQLiteConnection connection)
    {
        string sql = @"

        CREATE TABLE IF NOT EXISTS Brands(
            BrandID INTEGER PRIMARY KEY AUTOINCREMENT,
            BrandName TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Products(
            ProductID INTEGER PRIMARY KEY AUTOINCREMENT,
            ProductName TEXT NOT NULL,
            BrandID INTEGER,
            WarrantyEndDate DATE
        );

        CREATE TABLE IF NOT EXISTS Orders(
            OrderID INTEGER PRIMARY KEY AUTOINCREMENT,
            ProductID INTEGER,
            OrderDate DATE,
            Status TEXT
        );

        CREATE TABLE IF NOT EXISTS OrderLog(
            LogID INTEGER PRIMARY KEY AUTOINCREMENT,
            OrderID INTEGER,
            ActionDate DATETIME,
            ActionType TEXT
        );
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();
    }

    static void CreateViews(SQLiteConnection connection)
    {
        string sql = @"

        DROP VIEW IF EXISTS vw_ProductsOnWarranty;
        DROP VIEW IF EXISTS vw_OrdersProcessing;
        DROP VIEW IF EXISTS vw_TopBrands;

        CREATE VIEW vw_ProductsOnWarranty AS
        SELECT
            ProductID,
            ProductName,
            WarrantyEndDate
        FROM Products
        WHERE WarrantyEndDate >= DATE('now');

        CREATE VIEW vw_OrdersProcessing AS
        SELECT
            OrderID,
            ProductID,
            OrderDate,
            Status
        FROM Orders
        WHERE Status = 'В обработке';

        CREATE VIEW vw_TopBrands AS
        SELECT
            b.BrandName,
            COUNT(o.OrderID) AS OrdersCount
        FROM Brands b
        JOIN Products p ON b.BrandID = p.BrandID
        JOIN Orders o ON p.ProductID = o.ProductID
        GROUP BY b.BrandName;
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();
    }

    static void CreateTriggers(SQLiteConnection connection)
    {
        string sql = @"

        DROP TRIGGER IF EXISTS trg_OrderInsert;
        DROP TRIGGER IF EXISTS trg_WarrantyExpired;

        CREATE TRIGGER trg_OrderInsert
        AFTER INSERT ON Orders
        BEGIN
            INSERT INTO OrderLog
            (
                OrderID,
                ActionDate,
                ActionType
            )
            VALUES
            (
                NEW.OrderID,
                DATETIME('now'),
                'Создание заказа'
            );
        END;

        CREATE TRIGGER trg_WarrantyExpired
        AFTER UPDATE OF WarrantyEndDate ON Products
        WHEN NEW.WarrantyEndDate < DATE('now')
        BEGIN
            UPDATE Orders
            SET Status = 'Гарантия истекла'
            WHERE ProductID = NEW.ProductID;
        END;
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();
    }

    static void InsertTestData(SQLiteConnection connection)
    {
        string clearTables = @"
        DELETE FROM OrderLog;
        DELETE FROM Orders;
        DELETE FROM Products;
        DELETE FROM Brands;
        ";

        new SQLiteCommand(clearTables, connection).ExecuteNonQuery();

        string sql = @"

        INSERT INTO Brands (BrandName)
        VALUES ('Samsung');

        INSERT INTO Products
        (
            ProductName,
            BrandID,
            WarrantyEndDate
        )
        VALUES
        (
            'Galaxy S24',
            1,
            '2027-12-31'
        );
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();

        Console.WriteLine("Тестовые данные добавлены.");
    }

    static void AddOrder(SQLiteConnection connection)
    {
        string sql = @"

        INSERT INTO Orders
        (
            ProductID,
            OrderDate,
            Status
        )
        VALUES
        (
            1,
            DATE('now'),
            'В обработке'
        );
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();

        Console.WriteLine("Заказ создан.");
    }

    static void ShowLogs(SQLiteConnection connection)
    {
        Console.WriteLine("\n=== ЛОГ ЗАКАЗОВ ===");

        string sql = "SELECT * FROM OrderLog";

        SQLiteCommand command =
            new SQLiteCommand(sql, connection);

        SQLiteDataReader reader =
            command.ExecuteReader();

        while (reader.Read())
        {
            Console.WriteLine(
                $"LogID: {reader["LogID"]} | " +
                $"OrderID: {reader["OrderID"]} | " +
                $"{reader["ActionType"]} | " +
                $"{reader["ActionDate"]}");
        }
    }

    static void ExpireWarranty(SQLiteConnection connection)
    {
        string sql = @"

        UPDATE Products
        SET WarrantyEndDate = '2020-01-01'
        WHERE ProductID = 1;
        ";

        new SQLiteCommand(sql, connection).ExecuteNonQuery();

        Console.WriteLine("\nГарантия товара завершена.");
    }

    static void ShowOrders(SQLiteConnection connection)
    {
        Console.WriteLine("\n=== СПИСОК ЗАКАЗОВ ===");

        string sql = "SELECT * FROM Orders";

        SQLiteCommand command =
            new SQLiteCommand(sql, connection);

        SQLiteDataReader reader =
            command.ExecuteReader();

        while (reader.Read())
        {
            Console.WriteLine(
                $"OrderID: {reader["OrderID"]} | " +
                $"ProductID: {reader["ProductID"]} | " +
                $"Статус: {reader["Status"]}");
        }
    }
}