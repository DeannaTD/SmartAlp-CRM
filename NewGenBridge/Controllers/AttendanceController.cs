using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NewGenBridge.Helpers;
using NewGenBridge.Models;
using NewGenBridge.Services;
using NewGenBridge.ViewModels;
using System.Globalization;

namespace NewGenBridge.Controllers
{
    public class AttendanceController : Controller
    {
        AttendanceService _attendanceService;
        UserManager<NPUser> _userManager;

        public AttendanceController(AttendanceService attendanceService, UserManager<NPUser> userManager)
        {
            _attendanceService = attendanceService;
            _userManager = userManager;
        }

        public IActionResult GroupAttendance(int groupId, DateTime date)
        {
            date = DateHelper.GetStartDate(date);
            ViewBag.StartDate = date;
            ViewBag.GroupId = groupId;
            List<NPUser> students = _attendanceService.GetGroupAttendances(groupId, date);
            List<AttendanceViewModel> model = [];
            foreach (NPUser student in students)
            {
                List<Attendance> attendances = [];
                for(int i = 0; i<7; i++)
                {
                    attendances.Add(student.Attendances.FirstOrDefault(a => a.Date == date.AddDays(i)) ?? new Attendance() { Id = "unchecked"});
                }    
                model.Add(new AttendanceViewModel() 
                { 
                    StudentId = student.Id,
                    StudentName = student.FirstName + " " + student.LastName,
                    StudentUserName = student.UserName,
                    LessonId = student.CurrentLessonId ?? 1,
                    IsBlocked = student.StatusId == UserStatus.Blocked,
                    Attendances = attendances
                });
            }
            return PartialView("~/Views/Branch/GroupAttendance.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAttendance([FromBody] List<AttendanceTool>? data)
        {
            if (data == null || !ModelState.IsValid) return BadRequest();
            var changes = new Dictionary<(string StudentId, DateTime Date), int>();
            foreach (var mark in data)
            {
                if (string.IsNullOrWhiteSpace(mark.StudentId) ||
                    !int.TryParse(mark.State, out int state) || state < 0 || state > 2 ||
                    !DateTime.TryParseExact(mark.Stamp, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime date))
                {
                    return BadRequest();
                }
                changes[(mark.StudentId, date)] = state;
            }
            await _attendanceService.SaveMarksAsync(changes);
            return Ok(true);
        }
        
        public IActionResult StudentAttendance()
        {
            NPUser student = _userManager.GetUserAsync(User).Result;
            List<Attendance> attendances = _attendanceService.GetAttendances(student.Id);
            var groupedAttendances = attendances.GroupBy(a => new { a.Date.Year, a.Date.Month })
                                    .Select(g => new StudentAttendanceViewModel()
                                    {
                                        Year = g.Key.Year,
                                        Month = g.Key.Month,
                                        Attendances = g.ToList()
                                    });
            return PartialView("~/Views/Home/Attendance.cshtml", groupedAttendances);
        }
    }

    public struct AttendanceTool
    {
        public string StudentId { get; set; }
        public string State { get; set; }
        public string Stamp { get; set; }
    }
}
