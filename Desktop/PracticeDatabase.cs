using Microsoft.Data.Sqlite;

namespace PictureFrame;

internal static class PracticeDatabase
{
    // Take one consistent SQLite snapshot. Earlier builds continue to own v1.
    public static string Upgrade(string directory, string oldName, string newName)
    {
        var path = Path.Combine(directory, newName);
        var prior = Path.Combine(directory, oldName);
        if (File.Exists(path) || !File.Exists(prior)) return path;
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var src = new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource = prior, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
            using (var dest = new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource = temp, Pooling = false }.ToString()))
            {
                src.Open();
                dest.Open();
                src.BackupDatabase(dest);
            }
            try { File.Move(temp, path); }
            catch (IOException) when (File.Exists(path)) { }
        }
        finally { File.Delete(temp); }
        return path;
    }
}
