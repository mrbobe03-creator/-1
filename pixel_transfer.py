from pathlib import Path
from datetime import datetime, date
from decimal import Decimal
import sys

import pyodbc
from openpyxl import load_workbook

SERVER = r"localhost\SQLEXPRESS" 
DATABASE = "Pixel"
DRIVER = "ODBC Driver 18 for SQL Server"

WINDOWS_AUTH = True

FOLDER = Path(__file__).resolve().parent

def get_connection():
    if WINDOWS_AUTH:
        connection_string = (
            f"DRIVER={{{DRIVER}}};"
            f"SERVER={SERVER};"
            f"DATABASE={DATABASE};"
            "Trusted_Connection=yes;"
            "TrustServerCertificate=yes;"
        )
    else:
        connection_string = (
            f"DRIVER={{{DRIVER}}};"
            f"SERVER={SERVER};"
            f"DATABASE={DATABASE};"
            f"UID={SQL_LOGIN};PWD={SQL_PASSWORD};"
            "TrustServerCertificate=yes;"
        )

    return pyodbc.connect(connection_string)

def read_excel(file_name):
    path = FOLDER / file_name

    if not path.exists():
        raise FileNotFoundError(f"Не найден файл: {path}")

    workbook = load_workbook(path, data_only=True)
    sheet = workbook.active
    rows = list(sheet.iter_rows(values_only=True))

    if not rows:
        raise ValueError(f"Файл {file_name} пуст.")

    headers = [str(value).strip() if value is not None else "" for value in rows[0]]
    result = []

    for row in rows[1:]:
        if all(value is None for value in row):
            continue
        result.append(dict(zip(headers, row))) 
        return result


def text_value(value, field):
    if value is None or str(value).strip() == "":
        raise ValueError(f"Не заполнено обязательное поле: {field}")
    return str(value).strip()


def convert_date(value):
    if value is None or str(value).strip() == "":
        return None
    if isinstance(value, datetime):
        return value.date()
    if isinstance(value, date):
        return value
    return datetime.strptime(str(value).strip(), "%Y-%m-%d").date()


def find_id(cursor, table, id_column, name_column, value):
    cursor.execute(
        f"SELECT [{id_column}] FROM dbo.[{table}] WHERE [{name_column}] = ?",
        value
    )
    result = cursor.fetchone()

    if result is None:
        raise ValueError(f"Значение '{value}' не найдено в таблице {table}.")

    return result[0]


def insert_dictionary(cursor, table, column, values):
    for value in sorted(set(values), key=str):
        cursor.execute(
            f"INSERT INTO dbo.[{table}] ([{column}]) VALUES (?)",
            value
        )


def transfer_data(cursor):
    products = read_excel("Products_import.xlsx")
    users = read_excel("Users_import.xlsx")
    orders = read_excel("Orders_import.xlsx")
    items = read_excel("Order_items_import.xlsx")
    insert_dictionary(
        cursor, "Categories", "CategoryName",
        [text_value(row["Категория"], "Категория") for row in products]
    )
    insert_dictionary(
        cursor, "Manufacturers", "ManufacturerName",
        [text_value(row["Производитель"], "Производитель") for row in products]
    )
    insert_dictionary(
        cursor, "Suppliers", "SupplierName",
        [text_value(row["Поставщик"], "Поставщик") for row in products]
    )
    insert_dictionary(
        cursor, "Units", "UnitName",
        [text_value(row["Единица измерения"], "Единица измерения") for row in products]
    )
    insert_dictionary(
        cursor, "Roles", "RoleName",
        [text_value(row["Роль"], "Роль") for row in users]
    )
    insert_dictionary(
        cursor, "OrderStatuses", "StatusName",
        [text_value(row["Статус заказа"], "Статус заказа") for row in orders]
    )
    insert_dictionary(
        cursor, "PickupPoints", "PickupPointAddress",
        [text_value(row["Адрес пункта выдачи"], "Адрес пункта выдачи") for row in orders]
    )
    for row in products:
        price = Decimal(str(row["Цена"]))
        stock = int(row["Количество на складе"])
        discount = Decimal(str(row["Скидка, %"] or 0))

        cursor.execute(
            """
            INSERT INTO dbo.Products
            (Article, ProductName, CategoryID, Description,
             ManufacturerID, SupplierID, Price, UnitID,
             StockQuantity, DiscountPercent, PhotoPath)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            """,
            text_value(row["Артикул"], "Артикул"),
            text_value(row["Наименование"], "Наименование"),
            find_id(cursor, "Categories", "CategoryID", "CategoryName", row["Категория"]),
            row["Описание"],
            find_id(cursor, "Manufacturers", "ManufacturerID", "ManufacturerName", row["Производитель"]),
            find_id(cursor, "Suppliers", "SupplierID", "SupplierName", row["Поставщик"]),
            price,
            find_id(cursor, "Units", "UnitID", "UnitName", row["Единица измерения"]),
            stock,
            discount,
            str(row["Фото"]).strip() if row["Фото"] else None
        )

    for row in users:
        cursor.execute(
            """
            INSERT INTO dbo.Users (FullName, RoleID, Login, Password)
            VALUES (?, ?, ?, ?)
            """,
            text_value(row["ФИО"], "ФИО"),
            find_id(cursor, "Roles", "RoleID", "RoleName", row["Роль"]),
            text_value(row["Логин"], "Логин"),
            text_value(row["Пароль"], "Пароль")
        )

    for row in orders:
        cursor.execute(
            """
            INSERT INTO dbo.Orders
            (OrderArticle, OrderStatusID, PickupPointID, OrderDate, IssueDate)
            VALUES (?, ?, ?, ?, ?)
            """,
            text_value(row["Артикул заказа"], "Артикул заказа"),
            find_id(cursor, "OrderStatuses", "OrderStatusID", "StatusName", row["Статус заказа"]),
            find_id(cursor, "PickupPoints", "PickupPointID", "PickupPointAddress", row["Адрес пункта выдачи"]),
            convert_date(row["Дата заказа"]),
            convert_date(row["Дата выдачи"])
        )

    for row in items:
        order_article = text_value(row["Артикул заказа"], "Артикул заказа")
        product_article = text_value(row["Артикул товара"], "Артикул товара")
        quantity = int(row["Количество"])

        if quantity <= 0:
            raise ValueError(
                f"Количество должно быть больше нуля: заказ {order_article}, товар {product_article}"
            )

        cursor.execute(
            "SELECT OrderID FROM dbo.Orders WHERE OrderArticle = ?",
            order_article
        )
        order_result = cursor.fetchone()

        cursor.execute(
            "SELECT ProductID FROM dbo.Products WHERE Article = ?",
            product_article
        )
        product_result = cursor.fetchone()

        if order_result is None:
            raise ValueError(f"Заказ с артикулом {order_article} не найден.")
        if product_result is None:
            raise ValueError(f"Товар с артикулом {product_article} не найден.")

        cursor.execute(
            """
            INSERT INTO dbo.OrderItems (OrderID, ProductID, Quantity)
            VALUES (?, ?, ?)
            """,
            order_result[0],
            product_result[0],
            quantity
        )

    return {
        "Categories": len(set(row["Категория"] for row in products)),
        "Manufacturers": len(set(row["Производитель"] for row in products)),
        "Suppliers": len(set(row["Поставщик"] for row in products)),
        "Units": len(set(row["Единица измерения"] for row in products)),
        "Products": len(products),
        "Roles": len(set(row["Роль"] for row in users)),
        "Users": len(users),
        "PickupPoints": len(set(row["Адрес пункта выдачи"] for row in orders)),
        "OrderStatuses": len(set(row["Статус заказа"] for row in orders)),
        "Orders": len(orders),
        "OrderItems": len(items)
    }