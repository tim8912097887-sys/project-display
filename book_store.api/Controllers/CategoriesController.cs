using book_store.api.Constants;
using book_store.api.Data;
using book_store.api.Dtos.Category;
using book_store.api.Models;
using book_store.api.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace book_store.api.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class CategoriesController(AppDbContext dbContext) : Controller
    {
        private readonly AppDbContext _dbContext = dbContext;


        public async Task<ActionResult> GetAll(CancellationToken cancellationToken)
        {
            var categories = await _dbContext.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
            return View(categories);
        }

        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(CreateCategoryDto createCategoryDto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(createCategoryDto);
            }
            var nameExists = await _dbContext.Categories
                             .AnyAsync(c => c.Name == createCategoryDto.Name, cancellationToken);
            if (nameExists)
            {
                ModelState.AddModelError(
                    nameof(createCategoryDto.Name),
                    "This category name already exists.");
                return View(createCategoryDto);
            }
            var category = new Category
            {
                Name = createCategoryDto.Name
            };
            await _dbContext.Categories.AddAsync(category, cancellationToken);
            try
            {
             await _dbContext.SaveChangesAsync(cancellationToken);   
            } catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlException
                    && (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(createCategoryDto.Name),
                    "This category name already exists."
                );

                return View(createCategoryDto);
            }
            return RedirectToAction(nameof(GetAll));
        }

        public async Task<ActionResult> Edit(Guid id, CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                return NotFoundView();
            }
            var category = await _dbContext.Categories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (category is null)
            {
                return NotFoundView();
            }
            return View(new UpdateCategoryDto { Name = category.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(Guid id, UpdateCategoryDto updateCategoryDto,  CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                return NotFoundView();
            }
            if (!ModelState.IsValid)
            {
                return View(updateCategoryDto);
            }
           var category = await _dbContext.Categories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (category is null)
            {
                return NotFoundView();
            }
            var nameExists = await _dbContext.Categories
            .AnyAsync(
                c => c.Name == updateCategoryDto.Name && c.Id != id,
                cancellationToken
            );

            if (nameExists)
            {
                ModelState.AddModelError(
                    nameof(updateCategoryDto.Name),
                    "This category name already exists."
                );

                return View(updateCategoryDto);
            }
            category.Name = updateCategoryDto.Name;
            try
            {
             await _dbContext.SaveChangesAsync(cancellationToken);   
            } catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlException
                    && (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                ModelState.AddModelError(
                    nameof(updateCategoryDto.Name),
                    "This category name already exists."
                );

                return View(updateCategoryDto);
            }
            return RedirectToAction(nameof(GetAll));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id == Guid.Empty)
            {
                return NotFoundView();
            }

            var category = await _dbContext.Categories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (category is null)
            {
                return NotFoundView();
            }
            _dbContext.Categories.Remove(category);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return RedirectToAction(nameof(GetAll));
        }

        private ViewResult NotFoundView()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            var vm = new NotFoundPageViewModel
                {
                    Domain = "Category",
                    ActionController = "Categories",
                    ActionName = nameof(GetAll)
                };
            return View("~/Views/Shared/NotFound.cshtml", vm);
        }
    }
}
