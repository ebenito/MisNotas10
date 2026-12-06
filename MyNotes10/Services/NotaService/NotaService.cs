using System;
using System.Collections.Generic;
using System.Linq;
using MyNotes10.Models;
using SQLite.Net;
using SQLite.Net.Platform.WinRT;

namespace MyNotes10.Services.NotaService
{
    public class NotaService : INotaService
    {
        String path = App.DbConnectionString;

        public List<Nota> GetNotas()
        {
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var result = conn.Table<Nota>()
                    .Where(n => !n.IsDeleted)
                    .ToList();

                return BuildTree(result, true);
            }
        }

        public List<Nota> GetTrashNotas()
        {
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var result = conn.Table<Nota>()
                    .Where(n => n.IsDeleted)
                    .ToList();

                return BuildTree(result, true);
            }
        }

        public List<Nota> GetNotasByCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return GetNotas();
            }

            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var result = conn.Table<Nota>()
                    .Where(n => !n.IsDeleted && n.Categoria == category)
                    .ToList();

                return BuildTree(result, true);
            }
        }

        public List<string> GetCategorias()
        {
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                return conn.Table<Nota>()
                    .Where(n => !n.IsDeleted)
                    .Select(n => n.Categoria)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
            }
        }

        public int CountNotas()
        {
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                return conn.Table<Nota>().Count(n => !n.IsDeleted);
            }
        }

        public List<Nota> SearchNotas(string busca)
        {
            var texto = busca ?? string.Empty;

            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var result = (from n in conn.Table<Nota>()
                              where !n.IsDeleted && ((n.Asunto ?? string.Empty).Contains(texto) || (n.Detalle ?? string.Empty).Contains(texto))
                              select n).ToList();

                result.ForEach(n => n.TreeLevel = 0);
                return result.OrderBy(n => n.Asunto).ToList();
            }
        }

        public Nota GetNota(int id)
        {
            Nota result;
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                result = conn.Get<Nota>(id);
                result.Fecha = result.Fecha.ToLocalTime();
                if (string.IsNullOrWhiteSpace(result.Categoria))
                {
                    result.Categoria = "General";
                }
            }
            return result;
        }

        public void InsertOrUpdateNota(Nota nota)
        {
            if (nota == null)
            {
                return;
            }

            nota.Categoria = NormalizeCategory(nota.Categoria);
            if (nota.ParentId == nota.Id)
            {
                nota.ParentId = 0;
            }

            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                if (nota.Id > 0 && CreateCycle(conn, nota.Id, nota.ParentId))
                {
                    nota.ParentId = 0;
                }

                if (nota.Id.Equals(0))
                {
                    conn.RunInTransaction(() =>
                    {
                        conn.Insert(nota);
                    });
                }
                else
                {
                    conn.RunInTransaction(() =>
                    {
                        conn.Update(nota);
                    });
                }
            }
        }

        public void DeleteNota(Nota nota)
        {
            if (nota == null || nota.Id <= 0)
            {
                return;
            }

            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var notaDb = conn.Find<Nota>(nota.Id);
                if (notaDb == null)
                {
                    return;
                }

                if (!notaDb.IsDeleted)
                {
                    UpdateDeletedState(conn, notaDb.Id, true);
                }
                else
                {
                    DeleteCascade(conn, notaDb.Id);
                }
            }
        }

        public void RestoreNota(Nota nota)
        {
            if (nota == null || nota.Id <= 0)
            {
                return;
            }

            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                UpdateDeletedState(conn, nota.Id, false);
            }
        }

        public List<Nota> SortNotas(string sortOrder)
        {
            using (var conn = new SQLiteConnection(new SQLitePlatformWinRT(), path))
            {
                var asc = sortOrder == "ASC";
                var result = conn.Table<Nota>()
                    .Where(n => !n.IsDeleted)
                    .ToList();

                return BuildTree(result, asc);
            }
        }

        private List<Nota> BuildTree(List<Nota> source, bool asc)
        {
            var result = new List<Nota>();
            if (source == null || source.Count == 0)
            {
                return result;
            }

            var lookup = source.ToLookup(n => n.ParentId);
            var comparer = asc
                ? StringComparer.CurrentCultureIgnoreCase
                : StringComparer.CurrentCultureIgnoreCase;

            Action<int, int> appendChildren = null;
            appendChildren = (parentId, level) =>
            {
                var children = lookup[parentId]
                    .OrderBy(n => n.Asunto ?? string.Empty, comparer)
                    .ToList();

                if (!asc)
                {
                    children.Reverse();
                }

                foreach (var child in children)
                {
                    child.TreeLevel = level;
                    child.Categoria = NormalizeCategory(child.Categoria);
                    result.Add(child);
                    appendChildren(child.Id, level + 1);
                }
            };

            var rootNotes = source.Where(n => n.ParentId == 0 || !source.Any(x => x.Id == n.ParentId)).ToList();
            rootNotes = rootNotes.OrderBy(n => n.Asunto ?? string.Empty, comparer).ToList();
            if (!asc)
            {
                rootNotes.Reverse();
            }

            foreach (var root in rootNotes)
            {
                root.TreeLevel = 0;
                root.Categoria = NormalizeCategory(root.Categoria);
                result.Add(root);
                appendChildren(root.Id, 1);
            }

            return result;
        }

        private static string NormalizeCategory(string category)
        {
            return string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();
        }

        private static bool CreateCycle(SQLiteConnection conn, int noteId, int parentId)
        {
            if (parentId <= 0)
            {
                return false;
            }

            var all = conn.Table<Nota>().ToList();
            var currentParent = all.FirstOrDefault(n => n.Id == parentId);
            var visited = new HashSet<int>();

            while (currentParent != null)
            {
                if (currentParent.Id == noteId)
                {
                    return true;
                }

                if (!visited.Add(currentParent.Id) || currentParent.ParentId <= 0)
                {
                    break;
                }

                currentParent = all.FirstOrDefault(n => n.Id == currentParent.ParentId);
            }

            return false;
        }

        private static void UpdateDeletedState(SQLiteConnection conn, int noteId, bool isDeleted)
        {
            var all = conn.Table<Nota>().ToList();
            var targetIds = GetDescendantIds(all, noteId);

            conn.RunInTransaction(() =>
            {
                foreach (var id in targetIds)
                {
                    var item = all.FirstOrDefault(n => n.Id == id);
                    if (item == null)
                    {
                        continue;
                    }

                    item.IsDeleted = isDeleted;
                    conn.Update(item);
                }
            });
        }

        private static void DeleteCascade(SQLiteConnection conn, int noteId)
        {
            var all = conn.Table<Nota>().ToList();
            var targetIds = GetDescendantIds(all, noteId);

            conn.RunInTransaction(() =>
            {
                foreach (var id in targetIds)
                {
                    var item = all.FirstOrDefault(n => n.Id == id);
                    if (item != null)
                    {
                        conn.Delete(item);
                    }
                }
            });
        }

        private static List<int> GetDescendantIds(List<Nota> allNotes, int rootId)
        {
            var result = new List<int>();
            if (rootId <= 0)
            {
                return result;
            }

            var queue = new Queue<int>();
            queue.Enqueue(rootId);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (result.Contains(current))
                {
                    continue;
                }

                result.Add(current);

                foreach (var childId in allNotes.Where(n => n.ParentId == current).Select(n => n.Id))
                {
                    queue.Enqueue(childId);
                }
            }

            return result;
        }
    }
}
