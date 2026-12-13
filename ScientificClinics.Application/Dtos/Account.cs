using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class Account
    {
        public class registerModel
        {
            [Required(ErrorMessage ="ادخل البريد الالكترونى")]
            [EmailAddress(ErrorMessage ="البريد الألكترونى غير صحيح")]
            [DisplayName("البريد الالكترونى")]
            public string Email { set; get; }
            [Required(ErrorMessage = "ادخل كلمة المرور")]
            [RegularExpression(pattern: @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@!#$%^&*])[A-Za-z\d@!#$%^&*]{8,}$", ErrorMessage = "يجب أن تحتوي كلمة المرور على حرف صغير واحد على الأقل، وحرف كبير واحد على الأقل، ورقم واحد على الأقل، وحرف خاص مثل @، وأن تكون على الأقل 8 أحرف.")]
            [DisplayName("كلمة المرور")]
            public string Password { set; get; }
            [Required(ErrorMessage = "ادخل تاكيد كلمة المرور")]
            [Compare("Password",ErrorMessage ="كلمة المرور غير متطابقة")]
            [DisplayName(" تاكيد كلمة المرور")]
            public string ConfirmPassword { set; get; }
            [Required(ErrorMessage = "ادخل الأسم باللغة العربية")]
            [DisplayName("الأسم باللغة العربية")]
            public string ArName { set; get; }
        }
        public class loginModel
        {
            [Required(ErrorMessage = "ادخل البريد الالكترونى")]
            [DisplayName("البريد الالكترونى")]
            public string Email { set; get; }
            [Required(ErrorMessage = "ادخل كلمة المرور")]
            [DisplayName("كلمة المرور")]
            public string Password { set; get; }
            public string? ReturnUrl { set; get; }
            public bool isRemmber { set; get; } = false;
         }
        public class UserProfile
        {
            public string Id { set; get; }
            public string ArName { set; get; }
            public string EnName { set; get; }
            public string Address { set; get; }
            public string Birthday { set; get; }
            public string PhoneNumber { set; get; }
            public string Email { set; get; }
            public string faculty { set; get; }
            public string univercity { set; get; }
            public string Image { set; get; }
            public string Summery { set; get; }
 
        }
        public class userProfileEdit
        {
            public string Id { set; get; }
            [Required(ErrorMessage ="ادخل الأسم بااللغة العربية")]
            public string ArName { set; get; }
            public string? EnName { set; get; }
             public DateTime? Birthday { set; get; }
            [Required(ErrorMessage = "ادخل رقم الهاتف")]
            [DisplayName("رقم الهاتف")]
            public string PhoneNumber { set; get; }
            [Required(ErrorMessage = "ادخل البريد الالكترونى")]
            [EmailAddress(ErrorMessage = "البريد الألكترونى غير صحيح")]
            [DisplayName("البريد الالكترونى")]
            public string Email { set; get; }
            public int? facultyId { set; get; }
            public int? univercityId { set; get; }
            public int? CityId { set; get; }
            public int? SpeciltyId { set; get; }
            public int? countryId { set; get; }
            public IFormFile? ImageFile { set; get; }
            public string? Image { set; get; }
            public string? Summery { set; get; }
            [DisplayName("كلمة المرور القديمة")]
            public string? Password { set; get; }
             [DisplayName("كلمة المرور الجديدة")]
            [RegularExpression(pattern: @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@!#$%^&*])[A-Za-z\d@!#$%^&*]{8,}$", ErrorMessage = "يجب أن تحتوي كلمة المرور على حرف صغير واحد على الأقل، وحرف كبير واحد على الأقل، ورقم واحد على الأقل، وحرف خاص مثل @، وأن تكون على الأقل 8 أحرف.")]
             public string? newPassword { set; get; }
            public decimal? balance { set; get; } = 0;
        }

        public class SpacificData
        {
            public int Id { set; get; }
            public string Name { set; get; }

        }
    }

}
