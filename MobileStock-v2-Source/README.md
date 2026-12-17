# MobileStock | Desktop inventory lab final
For Huzaifa Ihsan • FA22-BCS-057 | Instructor Muhammad Abdullah

## Version 2

Close the old app. Extract this release to a separate folder. Run MobileStock.exe under the same Windows account to reuse the database. The app adds Receipts and Lines automatically.

Open Inventory to manage products. In New sale, choose a product and quantity, add to cart, repeat as needed, then complete and confirm. Sales history groups items by receipt number. The cart is temporary until confirmed. Checkout records the sale and changes stock in one SQLite transaction. Product changes or insufficient stock cancel the transaction.

Dashboard shows current units by category, all-time best sellers by units, and seven calendar days of sales in PKR. With the original demo stock, sell two Pixel 8 phones and one Redmi Buds 5 for PKR 288,500. Expect 37 remaining units.

Workspace.cs handles navigation and sales. Overview.cs draws the live charts. Store.cs also manages receipts and sale lines.

MobileStock manages phones and accessories by product variant. Each SKU identifies one model, capacity or colour. Quantities represent interchangeable units. Prices are whole Pakistani rupees.

## Run on 64-bit Windows

Extract the entire Windows ZIP to a writable folder. Open MobileStock.exe in the extracted folder. Keep the accompanying files together. The runtime and native SQLite library are included. No server or separate SDK is needed to run the published app.

## SCREENSHOTS
<img width="1919" height="1079" alt="image" src="https://github.com/user-attachments/assets/fc910e9f-8c07-4c3a-a12d-1252017e4b49" />
<img width="217" height="1037" alt="image" src="https://github.com/user-attachments/assets/1f2339ca-000f-448f-81f1-d03b40151d15" />
<img width="1919" height="1079" alt="image" src="https://github.com/user-attachments/assets/9d65ec86-dd77-4832-a6da-cb64a6dd188f" />
<img width="1919" height="1030" alt="image" src="https://github.com/user-attachments/assets/53d117fd-df84-415a-8aa8-737ceeaa9a6c" />
<img width="1599" height="1046" alt="image" src="https://github.com/user-attachments/assets/7505d818-c627-423e-8278-438525c05a3e" />
<img width="474" height="282" alt="image" src="https://github.com/user-attachments/assets/c807dc7b-0525-4407-99f7-3e4dbf940841" />

## Demonstration

1. Before recording sales, open Inventory. On an empty database choose Load demo. This inserts six fictional listings in one transaction. Expect 6 products, 40 units, 2 low and 1 sold out. Prices are illustrative.
2. Select Sold out and search for USB-C. Double-click the cable, change units to 12 and save. The filters reset and total units become 52.
3. Add CASE-01, brand Spigen, model Clear, category Case, price 2500, units 3 and minimum 3. The status is Low. Try the same SKU again to show duplicate protection.
4. Close and reopen. Search for CASE-01 to show persistence. Select Delete, cancel once and then confirm. Deleting permanently removes the row.
5. Clear filters shows all products. Refresh reloads the local database. The cards always describe the entire inventory. Retail value is the sum of price times units, not profit.

## Source and build

Install the Windows x64 .NET SDK 11.0.101 or newer stable 11.0 feature band. Open MobileStock.slnx or run these commands in the source folder. The initial restore needs NuGet access.

    dotnet run --project MobileStock
    dotnet run --project Tests
    dotnet publish MobileStock -c Release -r win-x64 --self-contained true -o publish

The Tests console project uses a temporary database and returns a nonzero exit code on failure. Run the demonstration above as a Windows GUI smoke test.

## Implementation

MobileStock/Program.cs builds the Windows Forms dashboard and modal editor. MobileStock/Store.cs contains the product record, schema, parameterized SQL and search predicate. The dashboard filters an in-memory snapshot suitable for a small shop. No sample data is inserted automatically.

SQLite creates %LOCALAPPDATA%\MobileStock\inventory.db for the current Windows user. Close all app windows before copying this file for backup. To restore, close the app, preserve the current file separately and put the backup at the same path.

Products uses an integer primary key, unique SKU, required brand/model/category, positive price, nonnegative units and minimum, and a revision counter. Updates and deletes check the revision to prevent stale edits. Zero units takes priority over the low threshold. If a conflict occurs, cancel editing and refresh.
