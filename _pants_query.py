import sqlite3
c = sqlite3.connect(r"src\DoGholoha.Web\dogholoha.dev.db")
print("tables", c.execute("select name from sqlite_master where type='table'").fetchall())
cols = c.execute("pragma table_info(Products)").fetchall()
print("cols", [x[1] for x in cols])
rows = c.execute("select Code, Name, Slug, Category, ImageUrl, StoreZone, IsActive from Products where Category=2").fetchall()
print("pants", len(rows))
for r in rows:
    code, name, slug, cat, image, zone, active = r
    print(f"{code}|{slug}|cat={cat}|zone={zone}|active={active}|img={image}")
