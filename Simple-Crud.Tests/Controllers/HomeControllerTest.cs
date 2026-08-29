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
        var product1 = new Product
        {
            ProductId = Guid.NewGuid(),
            Name = "Widget A",
            Price = 9.99m,
            Photos = new List<Photo>
            {
                new Photo { PhotoId = Guid.NewGuid(), Url = "widget-a-1.jpg" }
            }
        };
        var product2 = new Product
        {
            ProductId = Guid.NewGuid(),
            Name = "Widget B",
            Price = 19.99m,
            Photos = new List<Photo>()
        };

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
        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            Name = "Test Widget",
            Price = 9.99m
        };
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
        var targetProduct = new Product { ProductId = Guid.NewGuid(), Name = "Target", Price = 5.00m };
        var otherProduct = new Product { ProductId = Guid.NewGuid(), Name = "Other", Price = 15.00m };
        _context.Products.AddRange(targetProduct, otherProduct);
        _context.SaveChanges();

        // Act
        var result = _controller.GetProduct(targetProduct.ProductId);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        var returnedProduct = okResult.Value as Product;
        Assert.IsNotNull(returnedProduct);
        Assert.AreEqual("Target", returnedProduct.Name);
        Assert.AreNotEqual(otherProduct.ProductId, returnedProduct.ProductId);
    }

    [TestMethod]
    public void GetProduct_ReturnsProduct_WithEmptyPhotosList_WhenNoPhotosExist()
    {
        // Confirms Include() doesn't throw or return null when there's nothing to include
        // Arrange
        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            Name = "No Photos Widget",
            Price = 3.50m,
            Photos = new List<Photo>()
        };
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
}