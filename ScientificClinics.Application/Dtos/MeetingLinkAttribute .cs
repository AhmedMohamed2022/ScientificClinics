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
            if (value != null && !MeetingLinkPolicy.TryNormalize(value.ToString(), out _))
            {
                return new ValidationResult("يجب أن يكون الرابط عنوانًا صالحًا لاجتماع Zoom أو Google Meet.");
            }

            return ValidationResult.Success;
        }


    }
}
