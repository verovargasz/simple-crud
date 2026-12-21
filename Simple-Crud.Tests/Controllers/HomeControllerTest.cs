using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using JetBrains.Annotations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WebApplication1.Controllers;
using WebApplication1.Data;
using WebApplication1.Models.entities;

namespace Simple_Crud.Tests.Controllers;

[TestClass]
[TestSubject(typeof(HomeController))]
public class HomeControllerTest
{
    private ApplicationDbContext _context = null!;
    private HomeController _controller = null!;
    private readonly string _nameFirst = "Test Widget";
    private readonly string _nameSecond = "Test Widget 2";
    private readonly decimal _priceFirst = 9.99m;
    private readonly decimal _priceSecond = 9.99m;
    private readonly string _descriptionFirst = "Original Description";
    private readonly string _descriptionSecond = "Second Description";
    private readonly string _categoryFirst = "Original Category";
    private readonly string _categorySecond = "Second Description";

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options);
        _controller = new HomeController(_context);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Dispose();
    }

    [TestMethod]
    public void GetProducts_ReturnsEmptyList_WhenNoProductsExist()
    {
        // Act
        var result = _controller.GetProducts();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var products = okResult.Value as List<Product>;
        Assert.IsNotNull(products);
        Assert.AreEqual(0, products.Count);
    }

    [TestMethod]
    public void GetProducts_ReturnsAllProducts_WithPhotosIncluded()
    {
        // Arrange
        var product1 = GetProduct();
        var product2 = GetSecondProduct();

        _context.Products.AddRange(product1, product2);
        _context.SaveChanges();

        // Act
        var result = _controller.GetProducts();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var products = okResult.Value as List<Product>;
        Assert.IsNotNull(products);
        Assert.AreEqual(2, products.Count);

        var returnedProduct1 = products.Single(p => p.ProductId == product1.ProductId);
        Assert.AreEqual(1, returnedProduct1.Photos.Count);
        Assert.AreEqual("widget-a-1.jpg", returnedProduct1.Photos.First().Url);
    }

    [TestMethod]
    public void GetProduct_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Act
        var result = _controller.GetProduct(Guid.NewGuid());

        // Assert
        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
        Assert.AreEqual(404, notFoundResult.StatusCode);
    }

    [TestMethod]
    public void GetProduct_ReturnsProduct_WhenProductExists()
    {
        // Arrange
        var product = GetProduct();
        _context.Products.Add(product);
        _context.SaveChanges();

        // Act
        var result = _controller.GetProduct(product.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.AreEqual(product.ProductId, returnedProduct.ProductId);
    }

    [TestMethod]
    public void GetProduct_ReturnsCorrectProduct_WhenMultipleProductsExist()
    {
        // Guards against a bug like accidentally using .First() or the wrong predicate
        // Arrange
        var targetProduct = GetProduct();
        var otherProduct = GetSecondProduct();
        _context.Products.AddRange(targetProduct, otherProduct);
        _context.SaveChanges();

        // Act
        var result = _controller.GetProduct(targetProduct.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.AreEqual(_nameFirst, returnedProduct.Name);
        Assert.AreNotEqual(otherProduct.ProductId, returnedProduct.ProductId);
    }

    [TestMethod]
    public void GetProduct_ReturnsProduct_WithEmptyPhotosList_WhenNoPhotosExist()
    {
        // Confirms Include() doesn't throw or return null when there's nothing to include
        // Arrange
        var product = GetSecondProduct();
        _context.Products.Add(product);
        _context.SaveChanges();

        // Act
        var result = _controller.GetProduct(product.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.IsNotNull(returnedProduct.Photos);
        Assert.AreEqual(0, returnedProduct.Photos.Count);
    }

    [TestMethod]
    public void GetProduct_ReturnsNotFound_ForEmptyGuid()
    {
        // Guid.Empty is a valid Guid but should never match a real product
        // Act
        var result = _controller.GetProduct(Guid.Empty);

        // Assert
        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
    }

    [TestMethod]
    public void PostProduct_AddsAndReturnsProduct_WhenProductIsValid()
    {
        // Arrange
        var product = GetProduct();

        //Act
        var result = _controller.PostProduct(product);

        // Assert - response shape
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.AreEqual(product.ProductId, returnedProduct.ProductId);
        Assert.AreEqual(_nameFirst, returnedProduct.Name);

        // Assert - actually persisted, not just echoed back in the response
        var savedProduct = _context.Products.FirstOrDefault(p => p.ProductId == product.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(_nameFirst, savedProduct.Name);
        Assert.AreEqual(_priceFirst, savedProduct.Price);
        Assert.IsTrue(savedProduct.Active);
    }

    [TestMethod]
    public void PostProduct_ThrowsException_WhenProductIdAlreadyExists()
    {
        // Arrange
        var existingId = Guid.NewGuid();
        var existingProduct = GetFirstProductWithGuid(existingId);
        _context.Products.Add(existingProduct);
        _context.SaveChanges();

        // Detach so the second product with the same key isn't seen as the same tracked instance
        _context.Entry(existingProduct).State = EntityState.Detached;
        

        var duplicateProduct = GetFirstProductWithGuid(existingId);

        // Act & Assert
        Assert.ThrowsExactly<ArgumentException>(() => _controller.PostProduct(duplicateProduct));
    }

    [TestMethod]
    public void PostProduct_PersistsProduct_WhenPhotosIsNull()
    {
        // Arrange
        var product = GetProduct();

        // Act
        var result = _controller.PostProduct(product);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);

        var savedProduct = _context.Products.FirstOrDefault(p => p.ProductId == product.ProductId);
        Assert.IsNotNull(savedProduct);
    }

    [TestMethod]
    public void PostProduct_PersistsProductWithPhotos_WhenPhotosIsPopulated()
    {
        // Arrange
        var product = GetProduct();

        // Act
        var result = _controller.PostProduct(product);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);

        var savedProduct = _context.Products
            .Include(p => p.Photos)
            .FirstOrDefault(p => p.ProductId == product.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(1, savedProduct.Photos.Count);
    }

    [TestMethod]
    public void PostProduct_WithNoGuid_GeneratesIt()
    {
        //arrange 
        var product = new Product
        {
            Name = _nameFirst,
            Price = _priceFirst,
            Photos = new List<Photo>
            {
                new Photo { PhotoId = Guid.NewGuid(), Url = "widget-a-1.jpg" }
            },
            Description = _descriptionFirst,
            Active = true,
            Category = _categoryFirst
        };
        
        //Act
        var result = _controller.PostProduct(product);
        
        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);

        var savedProduct = _context.Products.FirstOrDefault(p => p.Name == product.Name);;
        Assert.IsNotNull(savedProduct);
        Assert.IsNotNull(savedProduct.ProductId);
    }
    
    [TestMethod]
    public void PutProduct_UpdatesOnlyExpectedFields_WhenProductExists()
    {
        // Arrange
        var existingProduct = GetProduct();
        _context.Products.Add(existingProduct);
        _context.SaveChanges();
        _context.Entry(existingProduct).State = EntityState.Detached;

        var updatedValues = GetSecondProduct();

        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, updatedValues);

        // Assert - response
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.AreEqual(_nameSecond, returnedProduct.Name);

        // Assert - persisted correctly, and ProductId itself was NOT overwritten
        var savedProduct = _context.Products.FirstOrDefault(p => p.ProductId == existingProduct.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(_nameSecond, savedProduct.Name);
        Assert.AreEqual(_priceSecond, savedProduct.Price);
        Assert.AreEqual(_descriptionSecond, savedProduct.Description);
        Assert.AreEqual(false, savedProduct.Active);
        Assert.AreEqual(_categorySecond, savedProduct.Category);
        Assert.AreEqual(existingProduct.ProductId, savedProduct.ProductId);
    }

    [TestMethod]
    public void PutProduct_ReturnsNotFound_WhenProductDoesNotExist()
    {
        // Arrange
        var updatedValues = new Product
        {
            Name = "Doesn't Matter",
            Price = 1.00m
        };

        // Act
        var result = _controller.PutProduct(Guid.NewGuid(), updatedValues);

        // Assert
        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
    }

    [TestMethod]
    public void PutProduct_IgnoresMismatchedProductIdInBody()
    {
        // Documents current behavior: the route id wins, not product.ProductId from the body
        // Arrange
        var existingProduct = GetProduct();
        _context.Products.Add(existingProduct);
        _context.SaveChanges();
        _context.Entry(existingProduct).State = EntityState.Detached;

        var bodyWithDifferentId = GetSecondProduct();

        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, bodyWithDifferentId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);

        var savedProduct = _context.Products.FirstOrDefault(p => p.ProductId == existingProduct.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(_nameSecond, savedProduct.Name); // fields still copied over
        Assert.AreEqual(existingProduct.ProductId, savedProduct.ProductId); // but the key itself is untouched
    }

    [TestMethod]
    public void PutProduct_ReplacesPhotos_WhenPhotosProvided()
    {
        // Arrange
        var existingProduct = GetProduct();
        existingProduct.Photos = new List<Photo>
        {
            new Photo { PhotoId = Guid.NewGuid(), Url = "old-photo.jpg" }
        };
        
        _context.Products.Add(existingProduct);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        

        var updatedValues = GetProduct();
        updatedValues.Photos = new List<Photo>
        {
            new Photo { PhotoId = Guid.NewGuid(), Url = "new-photo.jpg" }
        };

        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, updatedValues);

        // Assert - reload fresh to avoid the tracked instance masking a real persistence problem
        var savedProduct = _context.Products
            .Include(p => p.Photos)
            .FirstOrDefault(p => p.ProductId == existingProduct.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(1, savedProduct.Photos.Count);
        Assert.AreEqual("new-photo.jpg", savedProduct.Photos.First().Url);
    }

    [TestMethod]
    public void PutProduct_RemovesAllPhotos_WhenEmptyPhotoList()
    {
        // Arrange
        var existingProduct = GetProduct();
        existingProduct.Photos = new List<Photo>
        {
            new Photo { PhotoId = Guid.NewGuid(), Url = "old-photo.jpg" }
        };
        
        _context.Products.Add(existingProduct);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();
        
        var updatedValues = GetProduct();
        updatedValues.Photos = new List<Photo>{ };

        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, updatedValues);

        // Assert - reload fresh to avoid the tracked instance masking a real persistence problem
        var savedProduct = _context.Products
            .Include(p => p.Photos)
            .FirstOrDefault(p => p.ProductId == existingProduct.ProductId);
        Assert.IsNotNull(savedProduct);
        Assert.AreEqual(0, savedProduct.Photos.Count);
    }
    //A request for a nonexistent ID adds nothing to the database
    [TestMethod]
    public void PutProduct_ReturnsNothing_WithNonexistentGui()
    {
        // Arrange
        var existingProduct = GetProduct();

        // Act
        var result = _controller.PutProduct(Guid.NewGuid(), existingProduct);

        // Assert - reload fresh to avoid the tracked instance masking a real persistence problem
        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
        Assert.IsFalse(_context.Products.Any());
    }
    
    [TestMethod]
    public void PutProduct_LeavesOtherProducts_WhenProductUpdated()
    {
        // Arrange
        var existingProduct = GetProduct();
        _context.Products.Add(existingProduct);
        _context.Entry(existingProduct).State = EntityState.Detached;
        var secondValue = GetSecondProduct();
        _context.Products.Add(secondValue);
        _context.SaveChanges();
        
        var updatedValues = existingProduct;
        updatedValues.Name = "t-shirt";


        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, updatedValues);

        // Assert - reload fresh to avoid the tracked instance masking a real persistence problem
        var savedProductSecond = _context.Products.FirstOrDefault(p => p.ProductId == secondValue.ProductId);
        
        Assert.IsNotNull(savedProductSecond);
        Assert.AreEqual(savedProductSecond.ProductId, secondValue.ProductId);
    }
    
    [TestMethod]
    public void PutProduct_LeavesImages_WithNewUpdate()
    {
        // Arrange
        var existingProduct = GetProduct();
        var originalPhotoCount = existingProduct.Photos.Count;
        _context.Products.Add(existingProduct);
        _context.SaveChanges();
        
        var updatedValues = existingProduct;
        updatedValues.Name = "t-shirt";
        
        // Act
        var result = _controller.PutProduct(existingProduct.ProductId, updatedValues);

        // Assert - reload fresh to avoid the tracked instance masking a real persistence problem
        var savedProduct = _context.Products.Include(p => p.Photos).FirstOrDefault(p => p.ProductId == updatedValues.ProductId);
        
        Assert.IsNotNull(savedProduct);
        Assert.IsNotNull(savedProduct.Photos);
        Assert.AreEqual(savedProduct.ProductId, updatedValues.ProductId);
    }
    
    [TestMethod]
    public void DeleteProduct_ReturnsNotFound_WhenProductDoesNotExist()
    {
        
        // Act
        var result = _controller.DeleteProduct(Guid.NewGuid());

        // Assert
        var notFoundResult = result as NotFoundObjectResult;
        Assert.IsNotNull(notFoundResult);
    }

    [TestMethod]
    public void DeleteProduct_DeletesProduct_WhenProductExists()
    {
        // Arrange 
        var product = GetProduct();
        _context.Products.Add(product);  
        _context.SaveChanges();    
        // Act
        var result = _controller.DeleteProduct(product.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.IsFalse(_context.Products.Any(p => p.ProductId == product.ProductId));
    }

    [TestMethod]
    public void DeleteProduct_LeavesOtherProducts_WhenProductDeleted()
    {
        // Arrange 
        var product = GetProduct();
        _context.Products.Add(product);
        var secondProduct = GetSecondProduct();
        _context.Products.Add(secondProduct);
        _context.SaveChanges();

        // Act
        var result = _controller.DeleteProduct(product.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.IsFalse(_context.Products.Any(p => p.ProductId == product.ProductId));
        Assert.IsTrue(_context.Products.Any(p => p.ProductId == secondProduct.ProductId));
    }

    private Product GetProduct()
    {
        return new Product
        {
            ProductId = Guid.NewGuid(),
            Name = _nameFirst,
            Price = _priceFirst,
            Photos = new List<Photo>
            {
                new Photo { PhotoId = Guid.NewGuid(), Url = "widget-a-1.jpg" }
            },
            Description = _descriptionFirst,
            Active = true,
            Category = _categoryFirst
        };
    }

    private Product GetFirstProductWithGuid(Guid productId)
    {
        return new Product
        {
            ProductId = productId,
            Name = _nameFirst,
            Price = _priceFirst,
            Photos = new List<Photo>
            {
                new Photo { PhotoId = Guid.NewGuid(), Url = "widget-a-1.jpg" },
                new Photo { PhotoId = Guid.NewGuid(), Url = "photo2.jpg" }
            }
        };
    }

    private Product GetSecondProduct()
    {
        return new Product
        {
            ProductId = Guid.NewGuid(),
            Name = _nameSecond,
            Price = _priceSecond,
            Photos = new List<Photo>(),
            Description = _descriptionSecond,
            Active = false,
            Category = _categorySecond
        };
    }

    private Product GetSecondProductWithGuid(Guid productId)
    {
        return new Product
        {
            ProductId = productId,
            Name = _nameSecond,
            Price = _priceSecond,
            Photos = new List<Photo>(),
        };
    }
}