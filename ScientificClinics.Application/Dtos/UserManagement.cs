using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class UserManagement
    {
        public class User
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public string Email { set; get; }
            public string PhoneNumber { set; get; }
             
             
        }

        public class AddUser
        {
             public string Name { get; set; }
            [Required(ErrorMessage = "ادخل البريد الالكترونى")]
            [EmailAddress(ErrorMessage = "البريد الألكترونى غير صحيح")]
            [DisplayName("البريد الالكترونى")]
            public string Email { set; get; }
            [Required(ErrorMessage = "ادخل كلمة المرور")]
            [RegularExpression(pattern: @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@!#$%^&*])[A-Za-z\d@!#$%^&*]{8,}$", ErrorMessage = "يجب أن تحتوي كلمة المرور على حرف صغير واحد على الأقل، وحرف كبير واحد على الأقل، ورقم واحد على الأقل، وحرف خاص مثل @، وأن تكون على الأقل 8 أحرف.")]
            [DisplayName("كلمة المرور")]
            public string Password { set; get; }
            [Required(ErrorMessage = "ادخل تاكيد كلمة المرور")]
            [Compare("Password", ErrorMessage = "كلمة المرور غير متطابقة")]
            [DisplayName(" تاكيد كلمة المرور")]
            public string ConfirmPassword { set; get; }
        }
        public class EditUser
        {
            public string Id { get; set; }
            public string Name { get; set; }
            [Required(ErrorMessage = "ادخل البريد الالكترونى")]
            [EmailAddress(ErrorMessage = "البريد الألكترونى غير صحيح")]
            [DisplayName("البريد الالكترونى")]
            public string Email { set; get; }
             [RegularExpression(pattern: @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@!#$%^&*])[A-Za-z\d@!#$%^&*]{8,}$", ErrorMessage = "يجب أن تحتوي كلمة المرور على حرف صغير واحد على الأقل، وحرف كبير واحد على الأقل، ورقم واحد على الأقل، وحرف خاص مثل @، وأن تكون على الأقل 8 أحرف.")]
            [DisplayName("كلمة المرور")]
            public string? Password { set; get; }
             [Compare("Password", ErrorMessage = "كلمة المرور غير متطابقة")]
            [DisplayName(" تاكيد كلمة المرور")]
            public string? ConfirmPassword { set; get; }
        }



    }
}
