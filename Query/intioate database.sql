-- 1. جدول المستخدمين
CREATE TABLE Users (
    UserID INT PRIMARY KEY IDENTITY(1,1),
    FullName NVARCHAR(100) NOT NULL,
    Username NVARCHAR(50) UNIQUE NOT NULL,
    Email NVARCHAR(100) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(100) NOT NULL,
    IsOnline BIT DEFAULT 1,
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 2. جدول المشاريع
CREATE TABLE Projects (
    ProjectID INT PRIMARY KEY IDENTITY(1,1),
    ProjectName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    Deadline DATE NULL,
    Status NVARCHAR(30) DEFAULT 'In Progress',
    OwnerID INT FOREIGN KEY REFERENCES Users(UserID),
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 3. جدول المهام (ProjectID يقبل NULL للمهام الشخصية Personal)
CREATE TABLE Tasks (
    TaskID INT PRIMARY KEY IDENTITY(1,1),
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    Priority NVARCHAR(20) NOT NULL, -- Low, Medium, High, Urgent
    Status NVARCHAR(30) NOT NULL,   -- To do, In progress, Done
    Deadline DATE NULL,
    RemindOneDayBefore BIT DEFAULT 0,
    ProjectID INT NULL FOREIGN KEY REFERENCES Projects(ProjectID) ON DELETE CASCADE,
    AssignedTo INT FOREIGN KEY REFERENCES Users(UserID)
);

-- 4. جدول أعضاء المشروع
CREATE TABLE ProjectMembers (
    MemberID INT PRIMARY KEY IDENTITY(1,1),
    ProjectID INT FOREIGN KEY REFERENCES Projects(ProjectID) ON DELETE CASCADE,
    UserID INT FOREIGN KEY REFERENCES Users(UserID),
    Role NVARCHAR(30) DEFAULT 'Member', -- Owner, Member
    JoinedAt DATETIME DEFAULT GETDATE()
);

-- 5. جدول الإشعارات
CREATE TABLE Notifications (
    NotificationID INT PRIMARY KEY IDENTITY(1,1),
    UserID INT FOREIGN KEY REFERENCES Users(UserID),
    Title NVARCHAR(150) NOT NULL,
    Details NVARCHAR(255) NOT NULL,
    Category NVARCHAR(30) NOT NULL, -- Assigned, Completed, Deadline, Project, Overdue
    IsRead BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

-- 6. إدخال بيانات أعضاء التيم الـ 5
INSERT INTO Users (FullName, Username, Email, PasswordHash, IsOnline) VALUES
('Youssef Ramy', 'El3amed', 'Yousef@Gmail.com', 'Pass1234', 1),
('Ismail Maher', 'Ismail', 'Ismail@Gmail.com', 'Pass1234', 1),
('Galal Magdy', 'Galal', 'Galal@Gmail.com', 'Pass1234', 1),
('Mohamed Ashraf', 'Mohamed', 'Mohamed@Gmail.com', 'Pass1234', 0),
('Zeyad Tarek', 'Zeyad', 'Zeyad@Gmail.com', 'Pass1234', 1);

-- 7. إدخال المشروع الافتراضي
INSERT INTO Projects (ProjectName, Description, Deadline, Status, OwnerID) VALUES
('CS.312', 'Windows Form app, database and TCP server', '2026-11-30', 'In Progress', 1);

-- 8. ربط أعضاء التيم الـ 5 بالمشروع
INSERT INTO ProjectMembers (ProjectID, UserID, Role) VALUES
(1, 1, 'Owner'),
(1, 2, 'Member'),
(1, 3, 'Member'),
(1, 4, 'Member'),
(1, 5, 'Member');

-- 9. إدخال المهام التجريبية موزعة على التيم
INSERT INTO Tasks (Title, Description, Priority, Status, Deadline, ProjectID, AssignedTo) VALUES
('Gui Modern', 'Design WinForms screens', 'High', 'Done', '2026-11-04', 1, 4),
('Code', 'Implement ADO.NET logic', 'Medium', 'In progress', '2026-11-11', 1, 3),
('Design', 'Personal UI tweaks', 'Low', 'In progress', '2026-11-12', NULL, 1),
('Create SQL script', 'Build tables and relations', 'Urgent', 'In progress', '2026-10-29', 1, 2),
('Prepare demo scenario', 'Test all CRUD operations', 'High', 'To do', '2026-10-30', 1, 5);

-- 10. إدخال الإشعارات التجريبية بأسماء التيم
INSERT INTO Notifications (UserID, Title, Details, Category, IsRead) VALUES
(1, 'Ismail assigned you a task', '"Write test cases" · Medium priority · due Nov 8', 'Assigned', 0),
(1, 'Mohamed completed a task', '"Design ER diagram" is now Done', 'Completed', 0),
(1, 'Zeyad added you to a project', 'You are now a member of "Documentation"', 'Project', 1);
GO