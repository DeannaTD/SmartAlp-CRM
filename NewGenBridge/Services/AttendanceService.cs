using NewGenBridge.Helpers;
using NewGenBridge.Models;
using NewGenBridge.UoW;

namespace NewGenBridge.Services
{
    public class AttendanceService
    {
        UnitOfWork _unitOfWork;

        public AttendanceService(UnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task SaveMarksAsync(IReadOnlyDictionary<(string StudentId, DateTime Date), int> changes)
            => _unitOfWork.Attendances.SaveMarksAsync(changes);

        public List<NPUser> GetGroupAttendances(int groupId, DateTime date)
        {
            DateTime startDate = DateHelper.GetStartDate(date);
            List<NPUser> students = _unitOfWork.Users.GetStudentsWithAttendances(groupId);
            foreach (NPUser student in students)
            {
                student.Attendances = student.Attendances.Where(a => DateHelper.DateIsBetween(date, startDate, startDate.AddDays(6))).ToList();
            }
            return students;
        }

        public List<Attendance> GetAttendances(string userId)
        {
            return _unitOfWork.Attendances.GetStudentAttendances(userId);
        }

    }
}
