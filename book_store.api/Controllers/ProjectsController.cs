using book_store.api.Data;
using Microsoft.AspNetCore.Mvc;
using book_store.api.Models;
using Microsoft.EntityFrameworkCore;
using book_store.api.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace book_store.api.Controllers
{
    public class ProjectsController(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager
    ) : Controller
{
    private readonly AppDbContext _dbContext = dbContext;

    private readonly UserManager<ApplicationUser> _userManager =
        userManager;

    public async Task<ActionResult> GetAll(
        List<Guid>? categories,
        string? q,
        CancellationToken cancellationToken)
    {
        var currentUserId = _userManager.GetUserId(User);
        var query = _dbContext.Projects.AsNoTracking();

        // Keyword filter
        var searchTerm = q?.Trim();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(p =>
                p.Name.Contains(searchTerm) ||
                p.Description.Contains(searchTerm));
        }

        // Category filter
        var categoryIds = categories?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList() ?? [];

        if (categoryIds.Count > 0)
        {
            query = query.Where(p =>
                _dbContext.ProjectCategories.Any(pc =>
                    pc.ProjectId == p.Id &&
                    categoryIds.Contains(pc.CategoryId)));
        }

        var projects = await query
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var availableCategories = await GetAvailableCategoriesAsync(cancellationToken);

        var projectIds = projects.Select(p => p.Id).ToList();
        var categoryLookup = availableCategories.ToDictionary(c => c.Id, c => c.Name);

        var projectCategoryPairs = projectIds.Count == 0
            ? []
            : await _dbContext.ProjectCategories
                .AsNoTracking()
                .Where(pc => projectIds.Contains(pc.ProjectId))
                .ToListAsync(cancellationToken);

        var categoriesByProject = projectCategoryPairs
            .GroupBy(pc => pc.ProjectId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(pc => categoryLookup.GetValueOrDefault(pc.CategoryId))
                      .Where(name => !string.IsNullOrEmpty(name))
                      .Cast<string>()
                      .OrderBy(name => name)
                      .ToList());

        var vm = new ProjectListViewModel
        {
            SearchQuery = searchTerm,
            SelectedCategoryIds = categoryIds,
            AvailableCategories = availableCategories,
            Projects = projects.Select(p => new ProjectListItemViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                ImageUrl = p.ImageUrl,
                CategoryNames = categoriesByProject.GetValueOrDefault(p.Id) ?? [],
                CanManage = currentUserId is not null && p.OwnerId == currentUserId
            }).ToList()
        };

        return View(vm);
    }

    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFoundView();
        }

        var currentUserId = _userManager.GetUserId(User);

        var project = await _dbContext.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (project == null)
        {
            return NotFoundView();
        }

        var assignedCategories = await _dbContext.ProjectCategories
            .AsNoTracking()
            .Where(pc => pc.ProjectId == project.Id)
            .Join(
                _dbContext.Categories.AsNoTracking(),
                pc => pc.CategoryId,
                c => c.Id,
                (pc, c) => new CategoryOptionViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var vm = new ProjectDetailsViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            ImageUrl = project.ImageUrl,
            Categories = assignedCategories,
            CanManage = currentUserId is not null
                        && project.OwnerId == currentUserId
        };

        return View(vm);
    }

    [Authorize]
    public async Task<ActionResult> Create(CancellationToken cancellationToken)
    {
        var vm = new CreateProjectViewModel
        {
            AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken)
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Create(
        CreateProjectViewModel vm,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            vm.AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken);
            return View(vm);
        }

        var distinctCategoryIds = vm.CategoryIds.Distinct().ToList();
        bool categoriesExist = await CategoryIdsExistAsync(distinctCategoryIds, cancellationToken);
        if (!categoriesExist)
        {
            ModelState.AddModelError(
                nameof(vm.CategoryIds),
                "One or more selected categories are invalid.");

            vm.AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken);
            return View(vm);
        }

        var project = new Project
        {
            Name = vm.Name.Trim(),
            Description = vm.Description.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(vm.ImageUrl)
                ? null
                : vm.ImageUrl.Trim(),
            OwnerId = _userManager.GetUserId(User)!
        };

        await _dbContext.Projects.AddAsync(project, cancellationToken);

        var projectCategories = distinctCategoryIds.Select(categoryId =>
            new ProjectCategories
            {
                ProjectId = project.Id,
                CategoryId = categoryId
            });

        await _dbContext.ProjectCategories.AddRangeAsync(projectCategories, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(GetAll));
    }

    [Authorize]
    public async Task<ActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFoundView();
        }

        var project = await _dbContext.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == _userManager.GetUserId(User), cancellationToken);

        if (project == null)
        {
            return NotFoundView();
        }



        var selectedCategoryIds = await _dbContext.ProjectCategories
            .AsNoTracking()
            .Where(pc => pc.ProjectId == project.Id)
            .Select(pc => pc.CategoryId)
            .ToListAsync(cancellationToken);

        var vm = new EditProjectViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            ImageUrl = project.ImageUrl,
            CategoryIds = selectedCategoryIds,
            AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Edit(
        Guid id,
        EditProjectViewModel vm,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFoundView();
        }

        var project = await _dbContext.Projects
                    .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == _userManager.GetUserId(User), cancellationToken);

        if (project == null)
        {
            return NotFoundView();
        }
        vm.Id = id;

        if (!ModelState.IsValid)
        {
            vm.AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken);
            return View(vm);
        }

        var distinctCategoryIds = vm.CategoryIds.Distinct().ToList();
        bool categoriesExist = await CategoryIdsExistAsync(distinctCategoryIds, cancellationToken);
        if (!categoriesExist)
        {
            ModelState.AddModelError(
                nameof(vm.CategoryIds),
                "One or more selected categories are invalid.");

            vm.AvailableCategories = await GetAvailableCategoriesAsync(cancellationToken);
            return View(vm);
        }

        project.Name = vm.Name.Trim();
        project.Description = vm.Description.Trim();
        project.ImageUrl = string.IsNullOrWhiteSpace(vm.ImageUrl)
            ? null
            : vm.ImageUrl.Trim();

        await _dbContext.ProjectCategories
            .Where(pc => pc.ProjectId == project.Id)
            .ExecuteDeleteAsync(cancellationToken);

        var projectCategories = distinctCategoryIds.Select(categoryId =>
            new ProjectCategories
            {
                ProjectId = project.Id,
                CategoryId = categoryId
            });

        await _dbContext.ProjectCategories.AddRangeAsync(projectCategories, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(GetAll));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return NotFoundView();
        }

        var project = await _dbContext.Projects
                    .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == _userManager.GetUserId(User), cancellationToken);

        if (project == null)
        {
            return NotFoundView();
        }

        await _dbContext.ProjectCategories
            .Where(pc => pc.ProjectId == project.Id)
            .ExecuteDeleteAsync(cancellationToken);

        _dbContext.Projects.Remove(project);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(GetAll));
    }

    private ViewResult NotFoundView()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        var vm = new NotFoundPageViewModel
        {
            Domain = "Project",
            ActionController = "Projects",
            ActionName = nameof(GetAll)
        };
        return View("~/Views/Shared/NotFound.cshtml", vm);
    }

    private async Task<List<CategoryOptionViewModel>> GetAvailableCategoriesAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryOptionViewModel
            {
                Id = c.Id,
                Name = c.Name
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> CategoryIdsExistAsync(
        List<Guid> categoryIds,
        CancellationToken cancellationToken)
    {
        if (categoryIds.Count == 0)
        {
            return false;
        }

        var existingCount = await _dbContext.Categories
            .CountAsync(c => categoryIds.Contains(c.Id), cancellationToken);

        return existingCount == categoryIds.Count;
    }
}
}