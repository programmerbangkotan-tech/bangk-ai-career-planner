BAB 1. Ringkasan Aplikasi (.NET 8 & SQL Server)
Aplikasi ini adalah AI Career Planner berbasis kuesioner adaptif. Backend menggunakan Web API .NET 8, database SQL Server, dan menggunakan pustaka resmi/HTTP Client untuk terhubung ke LLM (seperti Gemini API atau Qwen via OpenRouter).

Fitur Utama
Dynamic Screening (Kuesioner Adaptif): Proses tanya-jawab dua tahap. Tahap 1 mengumpulkan data umum. Tahap 2 menggunakan AI untuk menganalisis Jawaban Tahap 1 dan menghasilkan pertanyaan pendalaman secara dinamis.

AI Roadmap Generator: AI memproses seluruh jawaban untuk menghasilkan peta jalan karier berupa penjelasan terstruktur dalam format Markdown dan kode bagan alur (flowchart).

Save & History Plan: Menggunakan Entity Framework Core (EF Core) untuk menyimpan rencana karier ke SQL Server agar bisa dibuka kembali.

BAB 2. Alur Aplikasi & Integrasi .NET 8
Frontend Request: User mengisi kuesioner umum dan mengirim data ke Controller/Endpoint .NET 8.

AI Interaction (Tahap 1): Backend .NET 8 menerima data, membungkusnya menjadi prompt, lalu mengirimkannya ke API AI menggunakan HttpClient atau SDK AI resmi.

Dynamic Response: AI mengembalikan 3-5 pertanyaan detail dalam format JSON. Backend meneruskan JSON ini langsung ke Frontend.

Final Generation: User menjawab pertanyaan detail. Frontend mengirim seluruh jawaban ke Backend. Backend meminta AI membuat dokumen final (Markdown + Kode Mermaid.js).

Storage: Backend menyimpan hasil akhir ke SQL Server menggunakan EF Core, lalu mengirimkan hasilnya ke Frontend untuk dirender.

BAB 3. Arsitektur Data & Skema SQL Server
Di dalam .NET 8, kita bisa memanfaatkan fitur System.Text.Json untuk memetakan objek C# langsung menjadi string JSON saat disimpan ke kolom NVARCHAR(MAX) di SQL Server.

1. Skema Database (T-SQL)
SQL
CREATE TABLE Users (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    CreatedAt DATETIME DEFAULT GETDATE()
);

CREATE TABLE CareerPlans (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    Title NVARCHAR(100) NOT NULL,
    
    -- Disimpan sebagai JSON String dari Objek C#
    GeneralScreeningAnswers NVARCHAR(MAX) NOT NULL, 
    AiFollowupQa NVARCHAR(MAX) NULL, 
    
    -- Output Teks dari AI
    CareerRoadmapMarkdown NVARCHAR(MAX) NULL, 
    FlowchartCode NVARCHAR(MAX) NULL,         
    
    CreatedAt DATETIME DEFAULT GETDATE(),
    
    CONSTRAINT FK_CareerPlans_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT CK_GeneralScreening_JSON CHECK (ISJSON(GeneralScreeningAnswers) > 0),
    CONSTRAINT CK_AiFollowup_JSON CHECK (AiFollowupQa IS NULL OR ISJSON(AiFollowupQa) > 0)
);
2. Representasi Entity Model di .NET 8 (C#)
Kamu bisa membuat kelas model seperti ini di proyek .NET 8 kamu:

C#
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public List<CareerPlan> CareerPlans { get; set; } = new();
}

public class CareerPlan
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;

    // Di .NET 8, string ini akan berisi serialisasi JSON dari jawaban user
    public string GeneralScreeningAnswers { get; set; } = string.Empty; 
    public string? AiFollowupQa { get; set; }

    public string? CareerRoadmapMarkdown { get; set; }
    public string? FlowchartCode { get; set; } // Berisi teks format Mermaid.js
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}

💡 Catatan Penting untuk Developer (.NET 8)
📌 1. Gunakan Asynchronous Programming (async/await)
Proses memanggil API AI (seperti Gemini atau Qwen) membutuhkan waktu beberapa detik (I/O Bound). Pastikan semua method di Controller atau Service .NET 8 kamu menggunakan async Task<IActionResult> agar thread pool aplikasi tidak terkunci (blocking) saat menunggu respons dari AI.

📌 2. Parsing JSON yang Fleksibel
Agar AI mengembalikan struktur pertanyaan yang rapi pada Tahap 2, mintalah AI mengembalikan format JSON yang baku (misal: {"questions": ["pertanyaan1", "pertanyaan2"]}). Di .NET 8, kamu bisa melakukan validasi dan parsing skema JSON ini dengan mudah menggunakan kelas JsonDocument atau melakukan deserialization langsung ke objek C# (strongly-typed).

📌 3. Kombinasi Mermaid.js & Markdown
Ingat untuk menyuruh AI mengeluarkan teks flowchart menggunakan format Mermaid.js. Di sisi Frontend (baik kamu pakai Blazor, Angular, React, atau Razor Pages), kamu cukup memasang library JavaScript Mermaid.js agar teks dari database langsung berubah menjadi diagram alur karier yang interaktif tanpa membebani server backend .NET kamu.