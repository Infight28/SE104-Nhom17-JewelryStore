using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Services.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Catalog;

[Route("api/v1/units")]
public sealed class UnitsController : SalesInventoryControllerBase
{
    private readonly IUnitService _unitService;

    public UnitsController(IUnitService unitService)
    {
        _unitService = unitService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var items = await _unitService.GetAllAsync(cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _unitService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUnitRequest request, CancellationToken cancellationToken) =>
        FromResult(await _unitService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUnitRequest request, CancellationToken cancellationToken) =>
        FromResult(await _unitService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        FromResult(await _unitService.DeleteAsync(id, cancellationToken));
}

[Route("api/v1/product-types")]
public sealed class ProductTypesController : SalesInventoryControllerBase
{
    private readonly IProductTypeService _productTypeService;

    public ProductTypesController(IProductTypeService productTypeService)
    {
        _productTypeService = productTypeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var items = await _productTypeService.GetAllAsync(cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _productTypeService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductTypeRequest request, CancellationToken cancellationToken) =>
        FromResult(await _productTypeService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductTypeRequest request, CancellationToken cancellationToken) =>
        FromResult(await _productTypeService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        FromResult(await _productTypeService.DeleteAsync(id, cancellationToken));
}

[Route("api/v1/products")]
public sealed class ProductsController : SalesInventoryControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ProductFilterRequest filter, CancellationToken cancellationToken)
    {
        var items = await _productService.SearchAsync(filter, cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _productService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken) =>
        FromResult(await _productService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken) =>
        FromResult(await _productService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        FromResult(await _productService.DeleteAsync(id, cancellationToken));
}

[Route("api/v1/suppliers")]
public sealed class SuppliersController : SalesInventoryControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SupplierFilterRequest filter, CancellationToken cancellationToken)
    {
        var items = await _supplierService.SearchAsync(filter, cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _supplierService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSupplierRequest request, CancellationToken cancellationToken) =>
        FromResult(await _supplierService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSupplierRequest request, CancellationToken cancellationToken) =>
        FromResult(await _supplierService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        FromResult(await _supplierService.DeleteAsync(id, cancellationToken));
}

[Route("api/v1/customers")]
public sealed class CustomersController : SalesInventoryControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] CustomerFilterRequest filter, CancellationToken cancellationToken)
    {
        var items = await _customerService.SearchAsync(filter, cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _customerService.GetByIdAsync(id, cancellationToken));

    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> GetHistory(int id, CancellationToken cancellationToken) =>
        FromResult(await _customerService.GetHistoryAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request, CancellationToken cancellationToken) =>
        FromResult(await _customerService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerRequest request, CancellationToken cancellationToken) =>
        FromResult(await _customerService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken) =>
        FromResult(await _customerService.DeleteAsync(id, cancellationToken));
}
