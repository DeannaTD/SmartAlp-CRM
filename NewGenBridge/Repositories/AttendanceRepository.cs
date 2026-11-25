using Microsoft.EntityFrameworkCore;
using NewGenBridge.Data;
using NewGenBridge.Models;

namespace NewGenBridge.Repositories
{
    public class AttendanceRepository : BaseRepository<Attendance>
    {
        public AttendanceRepository(ApplicationDbContext context) : base(context)
        {
        }

        public List<Attendance> GetStudentAttendances(string studentId)
        {
            return _dbSet.Where(a => a.UserId == studentId).ToList();
        }

        public async Task SaveMarksAsync(IReadOnlyDictionary<(string StudentId, DateTime Date), int> changes)
        {
            if (changes.Count == 0) return;
            var students = changes.Keys.Select(key => key.StudentId).Distinct().ToArray();
            var firstDay = changes.Keys.Min(key => key.Date);
            var lastDay = changes.Keys.Max(key => key.Date);
            // Protect absent cells too: concurrent retries must not both insert a mark.
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var rows = await _dbSet.Where(row => students.Contains(row.UserId) &&
                row.Date >= firstDay && row.Date <= lastDay).ToListAsync();
            var existing = rows.ToLookup(row => (row.UserId, row.Date));
            foreach (var (key, state) in changes)
            {
                var marks = existing[key];
                if (state == 0)
                    _dbSet.RemoveRange(marks);
                else if (marks.Any())
                    foreach (var mark in marks) mark.AttendanceStatus = state;
                else
                    _dbSet.Add(new Attendance { UserId = key.StudentId, Date = key.Date, AttendanceStatus = state });
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
