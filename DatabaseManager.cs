using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using UMFST.MIP.Variant2.Models;

namespace UMFST.MIP.Variant2.Database
{
    public class DatabaseManager
    {
        // Define the database file path.
        private const string DbFileName = "garage.db";
        private readonly string _connectionString = $"Data Source={DbFileName};Version=3;Foreign Keys=True;";

        public DatabaseManager()
        {
            // Ensure DB file exists on startup
            if (!File.Exists(DbFileName))
            {
                SQLiteConnection.CreateFile(DbFileName);
                ResetDatabase();
            }
        }

        private SQLiteConnection GetConnection()
        {
            var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            return conn;
        }

        #region Schema Management

        public void ResetDatabase()
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(conn))
            {
                // Disable foreign keys temporarily to allow dropping tables safely
                cmd.CommandText = "PRAGMA foreign_keys = OFF;";
                cmd.ExecuteNonQuery();

                cmd.CommandText = @"
                    DROP TABLE IF EXISTS Tests;
                    DROP TABLE IF EXISTS Diagnostics;
                    DROP TABLE IF EXISTS Invoices;
                    DROP TABLE IF EXISTS Parts;
                    DROP TABLE IF EXISTS Tasks;
                    DROP TABLE IF EXISTS WorkOrders;
                    DROP TABLE IF EXISTS Cars;
                    DROP TABLE IF EXISTS Clients;
                    DROP TABLE IF EXISTS Mechanics;
                ";
                cmd.ExecuteNonQuery();

                // Re-enable foreign keys
                cmd.CommandText = "PRAGMA foreign_keys = ON;";
                cmd.ExecuteNonQuery();

                // Recreate schema
                cmd.CommandText = @"
                    CREATE TABLE Mechanics (
                        MechanicId INTEGER PRIMARY KEY,
                        Name TEXT NOT NULL,
                        Specialization TEXT
                    );

                    CREATE TABLE Clients (
                        ClientId INTEGER PRIMARY KEY,
                        Name TEXT NOT NULL,
                        Email TEXT,
                        Phone TEXT
                    );

                    CREATE TABLE Cars (
                        CarId INTEGER PRIMARY KEY,
                        ClientId INTEGER NOT NULL,
                        Make TEXT,
                        Model TEXT,
                        Year INTEGER,
                        VIN TEXT,
                        Odometer INTEGER,
                        FOREIGN KEY(ClientId) REFERENCES Clients(ClientId)
                    );

                    CREATE TABLE WorkOrders (
                        WorkOrderId INTEGER PRIMARY KEY,
                        CarId INTEGER NOT NULL,
                        MechanicId INTEGER NOT NULL,
                        Date TEXT,
                        Description TEXT,
                        Status TEXT,
                        FOREIGN KEY(CarId) REFERENCES Cars(CarId),
                        FOREIGN KEY(MechanicId) REFERENCES Mechanics(MechanicId)
                    );

                    CREATE TABLE Tasks (
                        TaskId INTEGER PRIMARY KEY,
                        WorkOrderId INTEGER NOT NULL,
                        Description TEXT,
                        LaborHours REAL,
                        Rate REAL,
                        FOREIGN KEY(WorkOrderId) REFERENCES WorkOrders(WorkOrderId)
                    );

                    CREATE TABLE Parts (
                        PartId INTEGER PRIMARY KEY,
                        WorkOrderId INTEGER NOT NULL,
                        Name TEXT,
                        Quantity INTEGER,
                        UnitPrice REAL,
                        FOREIGN KEY(WorkOrderId) REFERENCES WorkOrders(WorkOrderId)
                    );

                    CREATE TABLE Invoices (
                        InvoiceId INTEGER PRIMARY KEY,
                        WorkOrderId INTEGER NOT NULL UNIQUE,
                        Amount REAL,
                        Date TEXT,
                        IsPaid INTEGER,
                        Currency TEXT,
                        FOREIGN KEY(WorkOrderId) REFERENCES WorkOrders(WorkOrderId)
                    );

                    CREATE TABLE Diagnostics (
                        DiagnosticId INTEGER PRIMARY KEY,
                        CarId INTEGER NOT NULL,
                        Date TEXT,
                        OBDCodes TEXT,
                        FOREIGN KEY(CarId) REFERENCES Cars(CarId)
                    );

                    CREATE TABLE Tests (
                        TestId INTEGER PRIMARY KEY,
                        DiagnosticId INTEGER NOT NULL,
                        Name TEXT,
                        Result TEXT,
                        IsOk INTEGER,
                        FOREIGN KEY(DiagnosticId) REFERENCES Diagnostics(DiagnosticId)
                    );
                ";
                cmd.ExecuteNonQuery();
            }
        }

        #endregion

        #region Insertion Methods

        // Generic helper to reduce repetitive code
        private void ExecuteInsert(string query, Action<SQLiteParameterCollection> addParameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(query, conn))
            {
                addParameters(cmd.Parameters);
                cmd.ExecuteNonQuery();
            }
        }

        public void InsertMechanic(Mechanic m)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Mechanics (MechanicId, Name, Specialization) VALUES (@id, @name, @spec)", p =>
            {
                p.AddWithValue("@id", m.MechanicId);
                p.AddWithValue("@name", m.Name);
                p.AddWithValue("@spec", m.Specialization);
            });
        }

        public void InsertClient(Client c)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Clients (ClientId, Name, Email, Phone) VALUES (@id, @name, @email, @phone)", p =>
            {
                p.AddWithValue("@id", c.ClientId);
                p.AddWithValue("@name", c.Name);
                p.AddWithValue("@email", c.Email);
                p.AddWithValue("@phone", c.Phone);
            });
        }

        public void InsertCar(Car c)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Cars (CarId, ClientId, Make, Model, Year, VIN, Odometer) VALUES (@id, @cid, @make, @model, @year, @vin, @odo)", p =>
            {
                p.AddWithValue("@id", c.CarId);
                p.AddWithValue("@cid", c.ClientId);
                p.AddWithValue("@make", c.Make);
                p.AddWithValue("@model", c.Model);
                p.AddWithValue("@year", c.Year);
                p.AddWithValue("@vin", c.VIN);
                p.AddWithValue("@odo", c.Odometer);
            });
        }

        public void InsertWorkOrder(WorkOrder wo)
        {
            ExecuteInsert("INSERT OR REPLACE INTO WorkOrders (WorkOrderId, CarId, MechanicId, Date, Description, Status) VALUES (@id, @cid, @mid, @date, @desc, @status)", p =>
            {
                p.AddWithValue("@id", wo.WorkOrderId);
                p.AddWithValue("@cid", wo.CarId);
                p.AddWithValue("@mid", wo.MechanicId);
                p.AddWithValue("@date", wo.Date);
                p.AddWithValue("@desc", wo.Description);
                p.AddWithValue("@status", wo.Status);
            });
        }

        public void InsertTask(Task t)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Tasks (TaskId, WorkOrderId, Description, LaborHours, Rate) VALUES (@id, @woid, @desc, @hours, @rate)", p =>
            {
                p.AddWithValue("@id", t.TaskId);
                p.AddWithValue("@woid", t.WorkOrderId);
                p.AddWithValue("@desc", t.Description);
                p.AddWithValue("@hours", t.LaborHours);
                p.AddWithValue("@rate", t.Rate);
            });
        }

        public void InsertPart(Part part)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Parts (PartId, WorkOrderId, Name, Quantity, UnitPrice) VALUES (@id, @woid, @name, @qty, @price)", p =>
            {
                // 'part' now refers to the Part object
                // 'p' refers to the SQLiteParameterCollection
                p.AddWithValue("@id", part.PartId);
                p.AddWithValue("@woid", part.WorkOrderId);
                p.AddWithValue("@name", part.Name);
                p.AddWithValue("@qty", part.Quantity);
                p.AddWithValue("@price", part.UnitPrice);
            });
        }

        public void InsertInvoice(Invoice i)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Invoices (InvoiceId, WorkOrderId, Amount, Date, IsPaid, Currency) VALUES (@id, @woid, @amt, @date, @paid, @curr)", p =>
            {
                p.AddWithValue("@id", i.InvoiceId);
                p.AddWithValue("@woid", i.WorkOrderId);
                p.AddWithValue("@amt", i.Amount);
                p.AddWithValue("@date", i.Date);
                p.AddWithValue("@paid", i.IsPaid ? 1 : 0);
                p.AddWithValue("@curr", i.Currency);
            });
        }

        public void InsertDiagnostic(Diagnostic d)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Diagnostics (DiagnosticId, CarId, Date, OBDCodes) VALUES (@id, @cid, @date, @codes)", p =>
            {
                p.AddWithValue("@id", d.DiagnosticId);
                p.AddWithValue("@cid", d.CarId);
                p.AddWithValue("@date", d.Date);
                p.AddWithValue("@codes", d.OBDCodes);
            });
        }

        public void InsertTest(Test t)
        {
            ExecuteInsert("INSERT OR REPLACE INTO Tests (TestId, DiagnosticId, Name, Result, IsOk) VALUES (@id, @did, @name, @res, @ok)", p =>
            {
                p.AddWithValue("@id", t.TestId);
                p.AddWithValue("@did", t.DiagnosticId);
                p.AddWithValue("@name", t.Name);
                p.AddWithValue("@res", t.Result);
                p.AddWithValue("@ok", t.IsOk ? 1 : 0);
            });
        }

        #endregion

        #region Existence Checks

        public bool DoesCarExist(int carId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT COUNT(1) FROM Cars WHERE CarId = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", carId);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public bool DoesMechanicExist(int mechanicId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT COUNT(1) FROM Mechanics WHERE MechanicId = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", mechanicId);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        #endregion

        #region Data Retrieval

        public List<WorkOrderViewModel> GetWorkOrders()
        {
            var list = new List<WorkOrderViewModel>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(conn))
            {
                // Complex query to aggregate costs and join tables efficiently
                cmd.CommandText = @"
                    SELECT 
                        wo.WorkOrderId,
                        c.Make || ' ' || c.Model AS CarName,
                        wo.Status,
                        CASE WHEN i.IsPaid = 1 THEN 'Paid' ELSE 'Unpaid' END AS PaidStatus,
                        (
                            COALESCE((SELECT SUM(t.LaborHours * t.Rate) FROM Tasks t WHERE t.WorkOrderId = wo.WorkOrderId), 0) +
                            COALESCE((SELECT SUM(p.Quantity * p.UnitPrice) FROM Parts p WHERE p.WorkOrderId = wo.WorkOrderId), 0)
                        ) AS TotalCost
                    FROM WorkOrders wo
                    LEFT JOIN Cars c ON wo.CarId = c.CarId
                    LEFT JOIN Invoices i ON wo.WorkOrderId = i.WorkOrderId
                    ORDER BY wo.WorkOrderId";

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new WorkOrderViewModel
                        {
                            WorkOrderId = Convert.ToInt32(reader["WorkOrderId"]),
                            Car = reader["CarName"].ToString(),
                            Status = reader["Status"].ToString(),
                            PaidStatus = reader["PaidStatus"].ToString(),
                            TotalCost = Convert.ToDecimal(reader["TotalCost"])
                        });
                    }
                }
            }
            return list;
        }

        public List<WorkOrder> GetWorkOrdersForExport()
        {
            // This needs to load full object graphs. 
            // For simplicity in this exam scenario, we will do a slightly less efficient but easier to write approach 
            // by loading basic WO info and then sub-items, or just using one big query and mapping it manually.
            // Given the requirements, we need to ensure we have Invoices, Tasks, and Parts loaded.

            var workOrders = new Dictionary<int, WorkOrder>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(conn))
            {
                // Load basic WO and Invoice info
                cmd.CommandText = @"
                    SELECT wo.*, c.Make, c.Model, i.IsPaid, i.InvoiceId
                    FROM WorkOrders wo
                    LEFT JOIN Cars c ON wo.CarId = c.CarId
                    LEFT JOIN Invoices i ON wo.WorkOrderId = i.WorkOrderId";

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var wo = new WorkOrder
                        {
                            WorkOrderId = Convert.ToInt32(reader["WorkOrderId"]),
                            Car = new Car { Make = reader["Make"].ToString(), Model = reader["Model"].ToString() },
                            Tasks = new List<Task>(),
                            Parts = new List<Part>()
                        };

                        if (reader["InvoiceId"] != DBNull.Value)
                        {
                            wo.Invoice = new Invoice { IsPaid = Convert.ToInt32(reader["IsPaid"]) == 1 };
                        }

                        workOrders.Add(wo.WorkOrderId, wo);
                    }
                }

                // Load Tasks
                cmd.CommandText = "SELECT * FROM Tasks";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int woId = Convert.ToInt32(reader["WorkOrderId"]);
                        if (workOrders.ContainsKey(woId))
                        {
                            workOrders[woId].Tasks.Add(new Task
                            {
                                LaborHours = Convert.ToDecimal(reader["LaborHours"]),
                                Rate = Convert.ToDecimal(reader["Rate"])
                            });
                        }
                    }
                }

                // Load Parts
                cmd.CommandText = "SELECT * FROM Parts";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int woId = Convert.ToInt32(reader["WorkOrderId"]);
                        if (workOrders.ContainsKey(woId))
                        {
                            workOrders[woId].Parts.Add(new Part
                            {
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                UnitPrice = Convert.ToDecimal(reader["UnitPrice"])
                            });
                        }
                    }
                }
            }

            return workOrders.Values.ToList();
        }

        public List<Client> GetClientsAndCars(string makeFilter, string yearFilter)
        {
            var clients = new Dictionary<int, Client>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(conn))
            {
                // Build query with optional filters
                string sql = @"
                    SELECT cl.ClientId, cl.Name, c.* FROM Clients cl
                    LEFT JOIN Cars c ON cl.ClientId = c.ClientId
                    WHERE 1=1";

                if (!string.IsNullOrEmpty(makeFilter) && makeFilter != "All")
                {
                    sql += " AND c.Make = @make";
                }
                if (!string.IsNullOrEmpty(yearFilter) && int.TryParse(yearFilter, out _))
                {
                    sql += " AND c.Year = @year";
                }

                cmd.CommandText = sql;
                if (!string.IsNullOrEmpty(makeFilter) && makeFilter != "All") cmd.Parameters.AddWithValue("@make", makeFilter);
                if (!string.IsNullOrEmpty(yearFilter) && int.TryParse(yearFilter, out int year)) cmd.Parameters.AddWithValue("@year", year);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int clientId = Convert.ToInt32(reader["ClientId"]);
                        if (!clients.ContainsKey(clientId))
                        {
                            clients[clientId] = new Client
                            {
                                ClientId = clientId,
                                Name = reader["Name"].ToString(),
                                Cars = new List<Car>()
                            };
                        }

                        if (reader["CarId"] != DBNull.Value)
                        {
                            clients[clientId].Cars.Add(new Car
                            {
                                CarId = Convert.ToInt32(reader["CarId"]),
                                Make = reader["Make"].ToString(),
                                Model = reader["Model"].ToString(),
                                Year = Convert.ToInt32(reader["Year"]),
                                VIN = reader["VIN"].ToString(),
                                Odometer = Convert.ToInt32(reader["Odometer"])
                            });
                        }
                    }
                }
            }
            return clients.Values.ToList();
        }

        public List<Car> GetCars()
        {
            var cars = new List<Car>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT * FROM Cars ORDER BY Make, Model", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    cars.Add(new Car
                    {
                        CarId = Convert.ToInt32(reader["CarId"]),
                        Make = reader["Make"].ToString(),
                        Model = reader["Model"].ToString(),
                        VIN = reader["VIN"].ToString()
                    });
                }
            }
            return cars;
        }

        public List<Diagnostic> GetDiagnosticsForCar(int carId)
        {
            var diags = new Dictionary<int, Diagnostic>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(conn))
            {
                cmd.CommandText = @"
                    SELECT d.DiagnosticId, d.Date, d.OBDCodes, t.Name AS TestName, t.Result, t.IsOk
                    FROM Diagnostics d
                    LEFT JOIN Tests t ON d.DiagnosticId = t.DiagnosticId
                    WHERE d.CarId = @carId
                    ORDER BY d.Date DESC";
                cmd.Parameters.AddWithValue("@carId", carId);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int diagId = Convert.ToInt32(reader["DiagnosticId"]);
                        if (!diags.ContainsKey(diagId))
                        {
                            diags[diagId] = new Diagnostic
                            {
                                DiagnosticId = diagId,
                                Date = reader["Date"].ToString(),
                                OBDCodes = reader["OBDCodes"].ToString(),
                                Tests = new List<Test>()
                            };
                        }

                        if (reader["TestName"] != DBNull.Value)
                        {
                            diags[diagId].Tests.Add(new Test
                            {
                                Name = reader["TestName"].ToString(),
                                Result = reader["Result"].ToString(),
                                IsOk = Convert.ToInt32(reader["IsOk"]) == 1
                            });
                        }
                    }
                }
            }
            return diags.Values.ToList();
        }

        // Helper for populating the filter combobox
        public List<string> GetDistinctMakes()
        {
            var makes = new List<string> { "All" };
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT DISTINCT Make FROM Cars ORDER BY Make", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    makes.Add(reader["Make"].ToString());
                }
            }
            return makes;
        }
        #endregion
    }
}