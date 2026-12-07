
using InventoryManagementSystem.Controllers;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryManagementSystem.Tests;

using Microsoft.AspNetCore.Http;

public class ProductsControllerTests
{
    private static AppDBContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDBContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDBContext(options);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithProducts()
    {
        // Arrange
        using var db = CreateDatabase();

        var category = new Category
        {
            Id = 1,
            Name = "Electronics"
        };

        db.Categories.Add(category);

        db.Products.Add(new Product
        {
            Name = "Laptop",
            Sku = "LAP001",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1,
            Category = category
        });

        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        // Act
        var result = await controller.GetAll();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var products = Assert.IsAssignableFrom<System.Collections.IEnumerable>(
            okResult.Value);

        Assert.NotNull(okResult.Value);
        Assert.Single(products.Cast<object>());
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();
        var controller = new ProductsController(db);

        // Act
        var result = await controller.GetById(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenProductIsValid()
    {
        // Arrange
        using var db = CreateDatabase();

        db.Categories.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.ProdcutCreateDto.ProductCreateDto
        {
            Name = "Laptop",
            Sku = "LAP001",
            Description = "Dell Laptop",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1
        };

        // Act
        var result = await controller.Create(dto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal("GetById", createdResult.ActionName);

        Assert.Single(db.Products);
        Assert.Equal("LAP001", db.Products.First().Sku);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenCategoryDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();
        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.ProdcutCreateDto.ProductCreateDto
        {
            Name = "Laptop",
            Sku = "LAP001",
            Description = "Dell Laptop",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 99
        };

        // Act
        var result = await controller.Create(dto);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(db.Products);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenSkuAlreadyExists()
    {
        // Arrange
        using var db = CreateDatabase();

        db.Categories.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        db.Products.Add(new Product
        {
            Name = "Old Laptop",
            Sku = "LAP001",
            Price = 40000,
            QuantityInStock = 5,
            ReorderLevel = 1,
            CategoryId = 1
        });

        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.ProdcutCreateDto.ProductCreateDto
        {
            Name = "New Laptop",
            Sku = "LAP001",
            Description = "New Dell Laptop",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1
        };

        // Act
        var result = await controller.Create(dto);

        // Assert
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(db.Products);
    }


    [Fact]
    public async Task Update_ReturnsNoContent_WhenProductIsUpdated()
    {
        // Arrange
        using var db = CreateDatabase();

        db.Categories.Add(new Category
        {
            Id = 1,
            Name = "Electronics"
        });

        var product = new Product
        {
            Name = "Old Laptop",
            Sku = "LAP001",
            Price = 40000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.ProductUpdateDto
        {
            Name = "Updated Laptop",
            Description = "Updated description",
            Price = 55000,
            ReorderLevel = 5,
            CategoryId = 1
        };

        // Act
        var result = await controller.Update(product.Id, dto);

        // Assert
        Assert.IsType<NoContentResult>(result);

        var updatedProduct = await db.Products.FindAsync(product.Id);

        Assert.NotNull(updatedProduct);
        Assert.Equal("Updated Laptop", updatedProduct.Name);
        Assert.Equal(55000, updatedProduct.Price);
        Assert.Equal(5, updatedProduct.ReorderLevel);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.ProductUpdateDto
        {
            Name = "Updated Laptop",
            Description = "Updated description",
            Price = 55000,
            ReorderLevel = 5,
            CategoryId = 1
        };

        // Act
        var result = await controller.Update(999, dto);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenProductHasNoStockHistory()
    {
        // Arrange
        using var db = CreateDatabase();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP001",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        // Act
        var result = await controller.Delete(product.Id);

        // Assert
        Assert.IsType<NoContentResult>(result);
        Assert.Empty(db.Products);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();
        var controller = new ProductsController(db);

        // Act
        var result = await controller.Delete(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Delete_ReturnsConflict_WhenProductHasStockHistory()
    {
        // Arrange
        using var db = CreateDatabase();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP001",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = 1
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();

        db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            QuantityChange = 5,
            StockAfter = 15,
            Reason = "Initial stock",
            PerformedBy = "TestUser"
        });

        await db.SaveChangesAsync();

        var controller = new ProductsController(db);

        // Act
        var result = await controller.Delete(product.Id);

        // Assert
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(db.Products);
    }

    [Fact]
    public async Task AdjustStock_IncreasesStock_WhenQuantityChangeIsPositive()
    {
        // Arrange
        using var db = CreateDatabase();

        var category = new Category { Name = "Electronics" };
        db.Categories.Add(category);
        db.SaveChanges();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP001",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        db.Products.Add(product);
        db.SaveChanges();

        var controller = new ProductsController(db);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var dto = new InventoryManagementSystem.DTO.StockAdjustmentDto
        {
            QuantityChange = 5,
            Reason = "New stock received"
        };

        // Act
        //var result = controller.AdjustStock(product.Id, dto);

        var result = await controller.AdjustStock(product.Id, dto);

        // Assert
        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(15, product.QuantityInStock);

        var movement = Assert.Single(db.StockMovements);
        Assert.Equal(5, movement.QuantityChange);
        Assert.Equal(15, movement.StockAfter);
        Assert.Equal("New stock received", movement.Reason);
    }


    [Fact]
    public async Task AdjustStock_DecreasesStock_WhenQuantityChangeIsNegative()
    {
        // Arrange
        using var db = CreateDatabase();

        var category = new Category { Name = "Electronics" };
        db.Categories.Add(category);
        db.SaveChanges();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP002",
            Price = 50000,
            QuantityInStock = 10,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        db.Products.Add(product);
        db.SaveChanges();

        var controller = new ProductsController(db);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var dto = new InventoryManagementSystem.DTO.StockAdjustmentDto
        {
            QuantityChange = -3,
            Reason = "Damaged stock"
        };

        // Act
        var result = await controller.AdjustStock(product.Id, dto);

        // Assert
        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(7, product.QuantityInStock);

        var movement = Assert.Single(db.StockMovements);
        Assert.Equal(-3, movement.QuantityChange);
        Assert.Equal(7, movement.StockAfter);
        Assert.Equal("Damaged stock", movement.Reason);
    }

    [Fact]
    public async Task AdjustStock_ReturnsBadRequest_WhenQuantityChangeIsZero()
    {
        // Arrange
        using var db = CreateDatabase();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.StockAdjustmentDto
        {
            QuantityChange = 0,
            Reason = "Stock correction"
        };

        // Act
        var result = await controller.AdjustStock(1, dto);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(db.StockMovements);
    }

    [Fact]
    public async Task AdjustStock_ReturnsBadRequest_WhenStockWouldBecomeNegative()
    {
        // Arrange
        using var db = CreateDatabase();

        var category = new Category { Name = "Electronics" };
        db.Categories.Add(category);
        db.SaveChanges();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP003",
            Price = 50000,
            QuantityInStock = 5,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        db.Products.Add(product);
        db.SaveChanges();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.StockAdjustmentDto
        {
            QuantityChange = -8,
            Reason = "Damaged stock"
        };

        // Act
        var result = await controller.AdjustStock(product.Id, dto);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(5, product.QuantityInStock);
        Assert.Empty(db.StockMovements);
    }

    [Fact]
    public async Task AdjustStock_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();

        var controller = new ProductsController(db);

        var dto = new InventoryManagementSystem.DTO.StockAdjustmentDto
        {
            QuantityChange = 5,
            Reason = "New stock received"
        };

        // Act
        var result = await controller.AdjustStock(999, dto);

        // Assert
        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(db.StockMovements);
    }

    [Fact]
    public async Task GetMovements_ReturnsMovements_WhenProductExists()
    {
        // Arrange
        using var db = CreateDatabase();

        var category = new Category { Name = "Electronics" };
        db.Categories.Add(category);
        db.SaveChanges();

        var product = new Product
        {
            Name = "Laptop",
            Sku = "LAP004",
            Price = 50000,
            QuantityInStock = 15,
            ReorderLevel = 2,
            CategoryId = category.Id
        };

        db.Products.Add(product);
        db.SaveChanges();

        db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            QuantityChange = 5,
            StockAfter = 15,
            Reason = "New stock received",
            PerformedBy = "TestUser"
        });

        db.SaveChanges();

        var controller = new ProductsController(db);

        // Act
        var result = await controller.GetMovements(product.Id);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }


    [Fact]
    public async Task GetMovements_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        using var db = CreateDatabase();

        var controller = new ProductsController(db);

        // Act
        var result = await controller.GetMovements(999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }



}
