using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.Statistics
{
    public class ChartDataPointDto
    {
        public string Label { get; set; } = "";
        public decimal Value { get; set; }
    }
}
