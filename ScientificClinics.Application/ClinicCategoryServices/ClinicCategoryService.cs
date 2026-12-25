using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;


namespace ScientificClinics.Application.ClinicCategoryServices
{
    public class ClinicCategoryService : IClinicCategoryService
    {
        private readonly IGenericRepository<ClinicCategory> _clinicCategoryRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;

        public ClinicCategoryService(IGenericRepository<ClinicCategory> clinicCategoryRepository
            , IUnitOfWork unitOfWork
            , IFileService fileService)
        {
            _clinicCategoryRepository = clinicCategoryRepository;
            _unitOfWork = unitOfWork;
            _fileService = fileService;
        }
        public void Create(ClinicCategoryDtoForAdd dto)
        {
            string imageUrl = "";
            if (dto.ImageFile != null)
            {
                imageUrl = _fileService.UploadImage(dto.ImageFile, "clinicCategory") ?? "";
            }
            ClinicCategory newClinicCategory = new ClinicCategory()
            {
                CreatedAt = DateOnly.FromDateTime(DateTime.Now),
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = imageUrl,
            };
            _clinicCategoryRepository.Add(newClinicCategory);
            _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
        }

        public void Delete(int id)
        {
            ClinicCategory clinicCategory = GetById(id);
            clinicCategory.IsDeleted = true;
             
           //_clinicCategoryRepository.Delete(GetById(id));
            _unitOfWork.SaveChanges();
        }

        public IEnumerable<ClinicCategoryDtoForShow> GetAll()
        {
            var data = (from q in _clinicCategoryRepository.GetAll(d => d.IsDeleted == false)
                        select new ClinicCategoryDtoForShow
                        {
                            Id = q.Id,
                            Name = q.Name,
                            Description = q.Description,
                            ImageUrl = q.ImageUrl,
                        }).AsEnumerable();
            return data;
        }

        public IEnumerable<ClinicCategoryDtoForSelect> GetAllForSelect()
        {
            var data = (from q in _clinicCategoryRepository.GetAll(d => d.IsDeleted == false)
                        select new ClinicCategoryDtoForSelect
                        {
                            Id = q.Id,
                            Name = q.Name,
                        }).AsEnumerable();
            return data;
        }

        private ClinicCategory GetById(int id)
        {
            var data =  _clinicCategoryRepository.GetById(id);

            return data;
        }
        public ClinicCategoryDtoForUpdate GetByIdForEdit(int id)
        {
            var clinicCategory = _clinicCategoryRepository.GetById(id);

            if (clinicCategory == null)
                return null;

            var data = new ClinicCategoryDtoForUpdate
            {
                Id = clinicCategory.Id,
                Name = clinicCategory.Name,
                Description = clinicCategory.Description,
                ImageUrl = clinicCategory.ImageUrl
            };

            return data;
        }
        public ClinicCategoryDtoForShow GetByIdForDetails(int id)
        {
            var clinicCategory = _clinicCategoryRepository.GetById(id);

            if (clinicCategory == null)
                return null;

            var data = new ClinicCategoryDtoForShow
            {
                Id = clinicCategory.Id,
                Name = clinicCategory.Name,
                Description = clinicCategory.Description,
                ImageUrl = clinicCategory.ImageUrl
            };

            return data;
        }

        public void Update(ClinicCategoryDtoForUpdate dto)
        {
            string imageUrl = "";
            if (dto.ImageFile != null)
            {
                imageUrl = _fileService.UploadImage(dto.ImageFile, "clinicCategory") ?? "";
            }
            ClinicCategory clinicCategory = GetById(dto.Id);
                if(clinicCategory !=null)
            {
                clinicCategory.Name = dto.Name;
                clinicCategory.UpdatedAt = DateOnly.FromDateTime(DateTime.Now);
                clinicCategory.ImageUrl = imageUrl;
                clinicCategory.Description = dto.Description;
            }
          
            _clinicCategoryRepository.Update(clinicCategory);
            _unitOfWork.SaveChanges();
        }
    }
}
