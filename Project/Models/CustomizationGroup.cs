using System;
using System.Collections.Generic;

namespace Project.Models;

public partial class CustomizationGroup
{
    public int CustomizationGroupId { get; set; }

    public int MenuItemId { get; set; }

    public string GroupName { get; set; } = null!;

    public string SelectionType { get; set; } = null!;

    public bool IsRequired { get; set; }

    public int MinSelection { get; set; }

    public int MaxSelection { get; set; }

    public int DisplayOrder { get; set; }

    public virtual ICollection<CustomizationOption> CustomizationOptions { get; set; } = new List<CustomizationOption>();

    public virtual MenuItem MenuItem { get; set; } = null!;
}
