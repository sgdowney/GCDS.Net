using Gcds.Net.Models;
using Gcds.Net.Properties;
using Gcds.Net.Renderer;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

using System.Text.Json;

namespace Gcds.Net.TagHelpers
{
    [HtmlTargetElement("gcds-checkboxes", Attributes = ItemsAttributeName, TagStructure = TagStructure.NormalOrSelfClosing)]
    [HtmlTargetElement("gcds-checkboxes", Attributes = ForAttributeName, TagStructure = TagStructure.NormalOrSelfClosing)]
    public class GcdsCheckboxesTagHelper(IGcdsHtmlGenerator generator) : TagHelper
    {
        private const string ForAttributeName = "gcds-for";
        private const string ItemsAttributeName = "options";
        private ICollection<string>? _currentValues;
        private static readonly JsonSerializerOptions _jsonSerializerOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

        [HtmlAttributeNotBound]
        [ViewContext]
        public required ViewContext ViewContext { get; set; }

        [HtmlAttributeName("name")]
        public string? Name { get; set; }

        [HtmlAttributeName(ForAttributeName)]
        public required ModelExpression For { get; set; }

        [HtmlAttributeName(ItemsAttributeName)]
        public required IEnumerable<ICheckboxRadioItemModel> Items { get; set; }

        [HtmlAttributeName("autofocus")]
        public bool Autofocus { get; set; } = false;

        [HtmlAttributeName("disabled")]
        public bool Disabled { get; set; } = false;

        [HtmlAttributeName("error-message")]
        public string? ErrorMessage { get; set; }

        [HtmlAttributeName("form")]
        public string? Form { get; set; }

        [HtmlAttributeName("hide-label")]
        public bool HideLabel { get; set; } = false;

        [HtmlAttributeName("hide-legend")]
        public bool HideLegend { get; set; } = false;

        [HtmlAttributeName("hint")]
        public string? Hint { get; set; }

        [HtmlAttributeName("legend")]
        public string? Legend { get; set; }

        [HtmlAttributeName("required")]
        public bool Required { get; set; } = false;

        [HtmlAttributeName("validate-on")]
        public ValidateOn? ValidateOn { get; set; }

        [HtmlAttributeName("value")]
        public string? Value { get; set; }

        protected IGcdsHtmlGenerator Generator { get; } = generator;

        public override void Init(TagHelperContext context)
        {
            ArgumentNullException.ThrowIfNull(context, nameof(context));

            if (For == null)
            {
                return;
            }

            if (For.Metadata == null)
            {
                throw new InvalidOperationException(ResourceFormat.FormatTagHelpers_NoProvidedMetadata("<gcds-checkboxes>", ForAttributeName, nameof(IModelMetadataProvider), For.Name));
            }
            _currentValues = Generator.GetCurrentValues(ViewContext, For.ModelExplorer, For.Name, true);
        }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            ArgumentNullException.ThrowIfNull(context, nameof(context));
            ArgumentNullException.ThrowIfNull(output, nameof(output));

            if (Items == null)
            {
                throw new InvalidOperationException(ResourceFormat.FormatTagHelpers_NoProvidedMetadata("<gcds-checkboxes>", ItemsAttributeName, nameof(IEnumerable<ICheckboxRadioItemModel>), "Items"));
            }
            else
            {
                //output.Attributes.Add(new TagHelperAttribute("options", JsonSerializer.Serialize(Items), HtmlAttributeValueStyle.SingleQuotes));
                output.Attributes.SetAttribute("options", JsonSerializer.Serialize(Items, _jsonSerializerOptions));
            }

            if (Autofocus)
            {
                output.CopyHtmlAttribute("autofocus", context);
            }

            if (Disabled)
            {
                output.Attributes.SetAttribute("disabled", "true");
            }

            if (ErrorMessage != null)
            {
                output.CopyHtmlAttribute("error-message", context);
            }

            if (Form != null)
            {
                output.CopyHtmlAttribute("form", context);
            }

            if (HideLabel)
            {
                output.CopyHtmlAttribute("hide-label", context);
            }

            if (HideLegend)
            {
                output.CopyHtmlAttribute("hide-legend", context);
            }

            if (Hint != null)
            {
                output.CopyHtmlAttribute("hint", context);
            }

            if (Legend != null)
            {
                output.CopyHtmlAttribute("legend", context);
            }

            if (Required)
            {
                output.CopyHtmlAttribute("required", context);
            }

            if (ValidateOn != null)
            {
                output.Attributes.SetAttribute("validate-on", ValidateOn.ToString());
            }

            if (Value != null)
            {
                output.CopyHtmlAttribute("value", context);
            }

            if (Name != null)
            {
                output.CopyHtmlAttribute(nameof(Name), context);
            }

            if (For == null)
            {
                return;
            }

            IDictionary<string, object> htmlAttributes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(For.Name) &&
                string.IsNullOrEmpty(ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix) &&
                !string.IsNullOrEmpty(Name))
            {
                htmlAttributes.Add("name", Name);
            }

            var tagBuilder = Generator.GenerateGcdsCheckboxes(ViewContext, For.ModelExplorer, For.Name, htmlAttributes);
            if (tagBuilder != null)
            {
                output.MergeAttributes(tagBuilder);
                if (tagBuilder.HasInnerHtml)
                {
                    output.PostContent.AppendHtml(tagBuilder.InnerHtml);
                }
            }
            if (_currentValues != null && _currentValues!.Count > 0) 
            { 
                output.Attributes.SetAttribute("value", JsonSerializer.Serialize(_currentValues));
            }
            
            string inputName = output.Attributes["name"].Value.ToString()!;
            output.Attributes.Add("id", $"gcds-{inputName}");
            if (!ViewContext.ModelState.IsValid)
            {
                if (ViewContext.ModelState.TryGetValue(inputName, out ModelStateEntry? entry))
                {
                    if (entry.ValidationState == ModelValidationState.Invalid)
                    {
                        output.Attributes.SetAttribute("error-message", entry.Errors[0].ErrorMessage);
                    }
                }
            }
        }
    }
}
