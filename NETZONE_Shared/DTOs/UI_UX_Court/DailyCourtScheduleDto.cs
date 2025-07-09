using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.UI_UX_Court
{
    public class DailyCourtScheduleDto
    {
        public DateTime Date { get; set; }
        public List<CourtScheduleDto> Courts { get; set; } = new List<CourtScheduleDto>();
    }
}
