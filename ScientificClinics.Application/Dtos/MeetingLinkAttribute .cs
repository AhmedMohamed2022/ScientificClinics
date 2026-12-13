using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    internal class MeetingLinkAttribute:ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value != null)
            {
                string url = value.ToString();

                // Regular expressions for Zoom, Agora, and Google Meet links
                Regex zoomRegex = new Regex(@"^(https://)?zoom\.us");
                Regex agoraRegex = new Regex(@"^(https://)?[a-zA-Z0-9-]+\.agora\.io");
                Regex googleMeetRegex = new Regex(@"^(https://)?meet\.google\.com(/[a-zA-Z0-9-]+)?$");

                if (!zoomRegex.IsMatch(url) && !agoraRegex.IsMatch(url) && !googleMeetRegex.IsMatch(url))
                {
                    return new ValidationResult("يجب أن يكون الرابط عنوانًا صالحًا لاجتماع Zoom أو Agora أو Google Meet.");
                }
            }

            return ValidationResult.Success;
        }


    }
}
