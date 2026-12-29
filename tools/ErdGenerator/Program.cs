using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Amanah;
using Microsoft.Data.Sqlite;

namespace ErdGenerator
{
    // Draws the ERD of the Amanah database as a PNG image.
    // The tables are read from a real (empty) database, so the picture always matches the code.
    //
    // Run from the project folder:  dotnet run --project tools/ErdGenerator
    public class Program
    {
        private const double BoxWidth = 400;
        private const double HeaderHeight = 40;
        private const double RowHeight = 30;
        private const double ColumnGap = 220;
        private const double RowGap = 60;
        private const double PageMargin = 40;
        private const double TitleHeight = 60;

        private static readonly Brush Ink = MakeBrush("#1F2937");
        private static readonly Brush Muted = MakeBrush("#64748B");
        private static readonly Brush Blue = MakeBrush("#1E3A5F");
        private static readonly Brush KeyRow = MakeBrush("#EFF6FF");
        private static readonly Pen BorderPen = new Pen(MakeBrush("#94A3B8"), 1);
        private static readonly Pen LinePen = new Pen(Blue, 2);

        [STAThread]
        public static void Main(string[] args)
        {
            string output = Path.GetFullPath(args.Length > 0 ? args[0] : Path.Combine("docs", "erd.png"));

            // A temporary folder, so the real shop data is never opened.
            // This must be set before DatabaseHelper is used for the first time.
            string tempFolder = Path.Combine(Path.GetTempPath(), "amanah-erd-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("AMANAH_DATA", tempFolder);

            List<Table> tables;

            try
            {
                // The same method the application calls at startup
                DatabaseHelper.InitializeDatabase();
                tables = ReadTables();
            }
            finally
            {
                if (Directory.Exists(tempFolder)) Directory.Delete(tempFolder, true);
            }

            PlaceTables(tables);

            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            SavePng(tables, output);

            Console.WriteLine($"ERD saved: {output}");

            foreach (Table table in tables)
            {
                Console.WriteLine($"  {table.Name}: {table.Columns.Count} columns, {table.ForeignKeys.Count} foreign keys");
            }
        }

        // ---------- 1. Read the schema ----------

        private static List<Table> ReadTables()
        {
            List<Table> tables = new List<Table>();

            using (SqliteConnection connection = DatabaseHelper.GetConnection())
            {
                connection.Open();

                // sqlite_master is SQLite's own list of tables
                Query(connection, "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'",
                    row => tables.Add(new Table { Name = row.GetString(0) }));

                foreach (Table table in tables)
                {
                    // Columns: 1 = name, 2 = type, 3 = NOT NULL, 5 = primary key
                    Query(connection, $"PRAGMA table_info(\"{table.Name}\")", row => table.Columns.Add(new Column
                    {
                        Name = row.GetString(1),
                        Type = row.GetString(2),
                        IsPrimaryKey = row.GetInt32(5) > 0,
                        IsRequired = row.GetInt32(3) == 1 || row.GetInt32(5) > 0
                    }));

                    // Foreign keys: 2 = parent table, 3 = column here, 4 = parent column, 6 = ON DELETE
                    Query(connection, $"PRAGMA foreign_key_list(\"{table.Name}\")", row => table.ForeignKeys.Add(new ForeignKey
                    {
                        ParentTable = row.GetString(2),
                        Column = row.GetString(3),
                        ParentColumn = row.IsDBNull(4) ? "Id" : row.GetString(4),
                        OnDelete = row.GetString(6)
                    }));

                    // Indexes with one column that are UNIQUE: 1 = index name, 2 = unique
                    List<string> uniqueIndexes = new List<string>();
                    Query(connection, $"PRAGMA index_list(\"{table.Name}\")", row =>
                    {
                        if (row.GetInt32(2) == 1) uniqueIndexes.Add(row.GetString(1));
                    });

                    foreach (string index in uniqueIndexes)
                    {
                        List<string> columns = new List<string>();
                        Query(connection, $"PRAGMA index_info(\"{index}\")", row => columns.Add(row.GetString(2)));

                        if (columns.Count == 1) table.Columns.First(c => c.Name == columns[0]).IsUnique = true;
                    }
                }
            }

            return tables;
        }

        private static void Query(SqliteConnection connection, string sql, Action<SqliteDataReader> readRow)
        {
            using (SqliteCommand command = new SqliteCommand(sql, connection))
            using (SqliteDataReader reader = command.ExecuteReader())
            {
                while (reader.Read()) readRow(reader);
            }
        }

        // ---------- 2. Choose a place for each table ----------

        // Each child table goes on the right of its parent. Tables without relations go below.
        private static void PlaceTables(List<Table> tables)
        {
            double left = PageMargin;
            double right = PageMargin + BoxWidth + ColumnGap;
            double y = PageMargin + TitleHeight;

            List<Table> waiting = new List<Table>(tables);

            foreach (Table parent in tables)
            {
                List<Table> children = waiting
                    .Where(t => t != parent && t.ForeignKeys.Any(f => f.ParentTable == parent.Name))
                    .ToList();

                if (children.Count == 0 || !waiting.Contains(parent)) continue;

                parent.Place = new Point(left, y);
                waiting.Remove(parent);

                double childY = y;
                foreach (Table child in children)
                {
                    child.Place = new Point(right, childY);
                    childY += child.Height + RowGap;
                    waiting.Remove(child);
                }

                y = Math.Max(y + parent.Height + RowGap, childY);
            }

            // Tables without relations, two in each row
            for (int i = 0; i < waiting.Count; i += 2)
            {
                List<Table> pair = waiting.Skip(i).Take(2).ToList();

                pair[0].Place = new Point(left, y);
                if (pair.Count == 2) pair[1].Place = new Point(right, y);

                y += pair.Max(t => t.Height) + RowGap;
            }
        }

        // ---------- 3. Draw ----------

        private static void SavePng(List<Table> tables, string file)
        {
            const double scale = 2; // sharp enough for printing

            double width = PageMargin * 2 + BoxWidth * 2 + ColumnGap;
            double height = tables.Max(t => t.Place.Y + t.Height) + PageMargin + 30;

            DrawingVisual visual = new DrawingVisual();

            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
                DrawText(dc, "Amanah database ERD", PageMargin, PageMargin - 8, 24, Blue, bold: true);

                foreach (Table table in tables)
                {
                    foreach (ForeignKey key in table.ForeignKeys)
                    {
                        DrawRelation(dc, tables.First(t => t.Name == key.ParentTable), table, key);
                    }
                }

                foreach (Table table in tables) DrawTable(dc, table);

                DrawText(dc, "PK = primary key    FK = foreign key    UQ = unique    Crow's foot = many",
                    PageMargin, height - 44, 13, Muted);
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(
                (int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (FileStream stream = File.Create(file))
            {
                encoder.Save(stream);
            }
        }

        private static void DrawTable(DrawingContext dc, Table table)
        {
            double x = table.Place.X;
            double y = table.Place.Y;

            dc.DrawRectangle(Brushes.White, BorderPen, new Rect(x, y, BoxWidth, table.Height));
            dc.DrawRectangle(Blue, null, new Rect(x, y, BoxWidth, HeaderHeight));
            DrawText(dc, table.Name, x + 14, y + 9, 17, Brushes.White, bold: true);

            y += HeaderHeight;

            foreach (Column column in table.Columns)
            {
                bool isForeignKey = table.ForeignKeys.Any(f => f.Column == column.Name);
                string key = column.IsPrimaryKey ? "PK" : isForeignKey ? "FK" : column.IsUnique ? "UQ" : "";

                if (key != "")
                {
                    dc.DrawRectangle(KeyRow, null, new Rect(x + 1, y, BoxWidth - 2, RowHeight - 1));
                }

                DrawText(dc, key, x + 14, y + 6, 13, Blue, bold: true);
                DrawText(dc, column.Name, x + 54, y + 6, 14, Ink, bold: key != "");
                DrawText(dc, column.Type, x + 200, y + 6, 13, Muted);
                DrawText(dc, column.IsRequired ? "NOT NULL" : "NULL", x + 300, y + 6, 13, Muted);

                y += RowHeight;
            }
        }

        // Line from the parent key to the child key: "one" mark at the parent, crow's foot at the child
        private static void DrawRelation(DrawingContext dc, Table parent, Table child, ForeignKey key)
        {
            Column childColumn = child.Columns.First(c => c.Name == key.Column);

            Point start = new Point(parent.Place.X + BoxWidth, parent.RowCenter(key.ParentColumn));
            Point end = new Point(child.Place.X, child.RowCenter(key.Column));
            double middle = (start.X + end.X) / 2;

            dc.DrawLine(LinePen, start, new Point(middle, start.Y));
            dc.DrawLine(LinePen, new Point(middle, start.Y), new Point(middle, end.Y));
            dc.DrawLine(LinePen, new Point(middle, end.Y), end);

            // Parent side: two bars = exactly one, bar + circle = zero or one
            dc.DrawLine(LinePen, new Point(start.X + 12, start.Y - 8), new Point(start.X + 12, start.Y + 8));
            if (childColumn.IsRequired)
                dc.DrawLine(LinePen, new Point(start.X + 19, start.Y - 8), new Point(start.X + 19, start.Y + 8));
            else
                dc.DrawEllipse(Brushes.White, LinePen, new Point(start.X + 24, start.Y), 6, 6);

            // Child side: circle = can be zero, crow's foot = many, bar = one
            dc.DrawEllipse(Brushes.White, LinePen, new Point(end.X - 24, end.Y), 6, 6);
            if (childColumn.IsUnique)
            {
                dc.DrawLine(LinePen, new Point(end.X - 10, end.Y - 8), new Point(end.X - 10, end.Y + 8));
            }
            else
            {
                dc.DrawLine(LinePen, new Point(end.X - 18, end.Y), new Point(end.X, end.Y - 9));
                dc.DrawLine(LinePen, new Point(end.X - 18, end.Y), new Point(end.X, end.Y + 9));
            }

            string many = childColumn.IsUnique ? "0..1" : "0..*";
            DrawText(dc, childColumn.IsRequired ? "1" : "0..1", start.X + 14, start.Y - 32, 14, Ink, bold: true);
            DrawText(dc, many, end.X - 42, end.Y + 12, 14, Ink, bold: true);
            DrawText(dc, "ON DELETE " + key.OnDelete, middle - 78, Math.Max(start.Y, end.Y) + 36, 12, Muted);
        }

        private static void DrawText(DrawingContext dc, string text, double x, double y, double size, Brush brush, bool bold = false)
        {
            Typeface font = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
                bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal);

            dc.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                font, size, brush, 2), new Point(x, y));
        }

        private static Brush MakeBrush(string color)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        // ---------- Classes that hold the schema ----------

        private class Table
        {
            public string Name { get; set; } = "";
            public List<Column> Columns { get; } = new List<Column>();
            public List<ForeignKey> ForeignKeys { get; } = new List<ForeignKey>();
            public Point Place { get; set; }

            public double Height => HeaderHeight + Columns.Count * RowHeight;

            public double RowCenter(string columnName)
            {
                int index = Columns.FindIndex(c => c.Name == columnName);
                return Place.Y + HeaderHeight + index * RowHeight + RowHeight / 2;
            }
        }

        private class Column
        {
            public string Name { get; set; } = "";
            public string Type { get; set; } = "";
            public bool IsPrimaryKey { get; set; }
            public bool IsRequired { get; set; }
            public bool IsUnique { get; set; }
        }

        private class ForeignKey
        {
            public string ParentTable { get; set; } = "";
            public string Column { get; set; } = "";
            public string ParentColumn { get; set; } = "";
            public string OnDelete { get; set; } = "";
        }
    }
}
