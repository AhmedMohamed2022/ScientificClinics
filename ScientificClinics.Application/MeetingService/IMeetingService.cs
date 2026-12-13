using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.MeetingService
{
    internal interface IMeetingService
    {
        public Task<(bool Successed, string[] Errors)> Add(string UID,string channel);
    }
}
