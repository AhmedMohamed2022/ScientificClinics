using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using ScientificClinics.Infrastructure;
using ScientificClinics.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;
using static ScientificClinics.Application.Dtos.ClinicSubCategoryDto;

namespace ScientificClinics.Application.ClinicSubCategoryService
{
    public class ClinicSubCategoryService :GenericRepository<ClinicSubCategory> , IClinicSubCategoryService
    {
         private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;
        private ApplicationDbContext _Subcategories;   

        public ClinicSubCategoryService(ApplicationDbContext Subcategories, IUnitOfWork unitOfWork, IFileService fileService):base(Subcategories)
        {
            _Subcategories = Subcategories;
            _unitOfWork = unitOfWork;
            _fileService = fileService;
        }
        public void Create(ClinicSubCategoryDtoForAdd dto)
        {
            string imageUrl = "";
            if (dto.ImageFile != null)
            {
                imageUrl = _fileService.UploadImage(dto.ImageFile, "clinicSubCategory") ?? imageUrl;
            }
            ClinicSubCategory newClinicSubCategory = new ClinicSubCategory()
            {
                CreatedAt = DateOnly.FromDateTime(DateTime.Now),
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = imageUrl,
                ClinicCategoryId=dto.mainCategoryId,
            };
             Add(newClinicSubCategory);
             _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
        }

        public void Delete(int id)
        {
            ClinicSubCategory clinciSubCategory = GetById(id);
            clinciSubCategory.IsDeleted = true;
             //Delete(GetById(id));
            _unitOfWork.SaveChanges();
        }

        public IQueryable<ClinicSubCategoryDtoForShow> GetAll()
        {
            var data = GetAll(d => d.IsDeleted == false).
                       Select(d => new ClinicSubCategoryDtoForShow
                       {
                           Id = d.Id,
                            Name = d.Name,
                            Description = d.Description,
                            ImageUrl = d.ImageUrl,
                        }).AsQueryable();
            return data;
        }

        public IEnumerable<ClinicSubCategoryDtoForSelect> GetAllForSelectByCatId(int MainCatId)
        {
            var query = GetAll(P => P.ClinicCategoryId == MainCatId && P.IsDeleted == false).
                Select(p => new ClinicSubCategoryDtoForSelect()
                {
                    Id = p.Id,
                    Name = p.Name

                }).ToList();
            return query;
        }

        private ClinicSubCategory GetByIdi(int id)
        {
            ClinicSubCategory data = GetById(id);

            return data;
        }
        public ClinicSubCategoryDtoForUpdate GetByIdForEdit(int id)
        {
            ClinicSubCategory clinciSubCategory = GetById(id);

            if (clinciSubCategory == null)
                return null;

            var data = new ClinicSubCategoryDtoForUpdate
            {
                Id = clinciSubCategory.Id,
                Name = clinciSubCategory.Name,
                Description = clinciSubCategory.Description,
                ImageUrl = clinciSubCategory.ImageUrl
            };

            return data;
        }
        public ClinicSubCategoryDtoForShow GetByIdForDetails(int id)
        {
            var clinciSubCategory =_Subcategories.clinicSubCategories.Include(c=>c.ClinicCategory).FirstOrDefault(c=>c.Id==id);
            if (clinciSubCategory == null)
                return null;

            var data = new ClinicSubCategoryDtoForShow
            {
                Id = clinciSubCategory.Id,
                Name = clinciSubCategory.Name,
                Description = clinciSubCategory.Description,
                ImageUrl = clinciSubCategory.ImageUrl,
                MainCatgoryName = clinciSubCategory?.ClinicCategory?.Name 
            };

            return data;
        }

        public void Update(ClinicSubCategoryDtoForUpdate dto)
        {
            ClinicSubCategory clinicsubCategory = GetById(dto.Id);

            string imageUrl = clinicsubCategory.ImageUrl;
            if (dto.ImageFile != null)
            {
                imageUrl = _fileService.UploadImage(dto.ImageFile, "clinicSubCategory") ?? imageUrl;
            }
            if (clinicsubCategory != null)
            {
                clinicsubCategory.Name = dto.Name;
                clinicsubCategory.UpdatedAt = DateOnly.FromDateTime(DateTime.Now);
                clinicsubCategory.ImageUrl = imageUrl;
                clinicsubCategory.Description = dto.Description;
            }

            Update(clinicsubCategory);
            _unitOfWork.SaveChanges();
        }
    }
}
