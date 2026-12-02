using Gcds.Net.Models;
using Gcds.Net.Properties;
using Gcds.Net.Renderer;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Gcds.Net.TagHelpers
{

    [HtmlTargetElement("gcds-input", Attributes = ForAttributeName, TagStructure = TagStructure.NormalOrSelfClosing)]
    public class GcdsInputTagHelper(IGcdsHtmlGenerator generator) : TagHelper
    {
        private const string ForAttributeName = "gcds-for";

        /// <inheritdoc />
        public override int Order => -1000;

        /// <summary>
        /// Gets the <see cref="IHtmlGenerator"/> used to generate the <see cref="InputTagHelper"/>'s output.
        /// </summary>
        protected IGcdsHtmlGenerator Generator { get; } = generator;

        [HtmlAttributeNotBound]
        [ViewContext]
        public required ViewContext ViewContext { get; set; }

        [HtmlAttributeName(ForAttributeName)]
        public required ModelExpression For { get; set; }

        [HtmlAttributeName("type")]
        public InputType InputType { get; set; }

        public string? Name { get; set; }

        [HtmlAttributeName("input-id")]
        public string? InputId { get; set; }

        [HtmlAttributeName("label")]
        public string? Label { get; set; }

        [HtmlAttributeName("autocomplete")]
        public string? Autocomplete { get; set; }

        [HtmlAttributeName("autofocus")]
        public bool Autofocus { get; set; }

        [HtmlAttributeName("disabled")]
        public bool Disabled { get; set; }

        [HtmlAttributeName("error-message")]
        public string? ErrorMessage { get; set; }

        [HtmlAttributeName("form")]
        public string? Form { get; set; }

        [HtmlAttributeName("hide-label")]
        public bool HideLabel { get; set; }

        [HtmlAttributeName("hint")]
        public string? Hint { get; set; }

        [HtmlAttributeName("inputmode")]
        public InputMode? InputMode { get; set; }

        [HtmlAttributeName("max")]
        public int? Max { get; set; }

        [HtmlAttributeName("maxlength")]
        public int? MaxLength { get; set; }

        [HtmlAttributeName("min")]
        public int? Min { get; set; }

        [HtmlAttributeName("minlength")]
        public int? MinLength { get; set; }

        [HtmlAttributeName("pattern")]
        public string? Pattern { get; set; }

        [HtmlAttributeName("readonly")]
        public bool Readonly { get; set; }

        [HtmlAttributeName("required")]
        public bool Required { get; set; }

        [HtmlAttributeName("size")]
        public int? Size { get; set; }

        [HtmlAttributeName("step")]
        public int? Step { get; set; }

        [HtmlAttributeName("suggestions")]
        public IEnumerable<string>? Suggestions { get; set; }

        [HtmlAttributeName("validate-on")]
        public ValidateOn? ValidateOn { get; set; }

        [HtmlAttributeName("value")]
        public string? Value { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(output);

            bool setId = false;

            // Pass through attributes that are also well-known HTML attributes. Must be done prior to any copying
            // from a TagBuilder.
            output.Attributes.Add("type", InputType);

            if (Name != null)
            {
                output.CopyHtmlAttribute("name", context);
            }

            if (InputId != null) {
                output.CopyHtmlAttribute("input-id", context);
                setId = true;
            }

            if (Label != null) {
                output.CopyHtmlAttribute("label", context);
            }

            if (Autocomplete != null)
            {
                output.CopyHtmlAttribute("autocomplete", context);
            }

            if (Autofocus)
            {
                output.CopyHtmlAttribute("autofocus", context);
            }

            if (Disabled)
            {
                output.CopyHtmlAttribute("disabled", context);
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

            if (Hint != null)
            {
                output.CopyHtmlAttribute("hint", context);
            }

            if (InputMode != null)
            {
                output.CopyHtmlAttribute("inputmode", context);
            }

            if (Max != null)
            {
                output.CopyHtmlAttribute("max", context);
            }   

            if (MaxLength != null)
            {
                output.CopyHtmlAttribute("maxlength", context);
            }

            if (Min != null)
            {
                output.CopyHtmlAttribute("min", context);
            }

            if (MinLength != null)
            {
                output.CopyHtmlAttribute("minlength", context);
            }

            if (Pattern != null)
            {
                output.CopyHtmlAttribute("pattern", context);
            }

            if (Readonly)
            {
                output.CopyHtmlAttribute("readonly", context);
            }

            if (Required)
            {
                output.CopyHtmlAttribute("required", context);
            }

            if (Size != null)
            {
                output.CopyHtmlAttribute("size", context);
            }

            if (Step != null)
            {
                output.CopyHtmlAttribute("step", context);
            }

            if (Suggestions != null)
            {
                output.CopyHtmlAttribute("suggestions", context);
            }

            if (ValidateOn != null)
            {
                output.CopyHtmlAttribute("validate-on", context);
            }

            if (Value != null)
            {
                output.CopyHtmlAttribute("value", context);
            }

            // Note null or empty For.Name is allowed because TemplateInfo.HtmlFieldPrefix may be sufficient.
            // IHtmlGenerator will enforce name requirements.
            var metadata = For.Metadata;
            var modelExplorer = For.ModelExplorer;
            if (metadata == null)
            {
                throw new InvalidOperationException(ResourceFormat.FormatTagHelpers_NoProvidedMetadata(
                "<gcds-input>",
                ForAttributeName,
                nameof(IModelMetadataProvider),
                For.Name));
            }

            // Ensure Generator does not throw due to empty "fullName" if user provided a name attribute.
            IDictionary<string, object> htmlAttributes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase); //null;
            if (string.IsNullOrEmpty(For.Name) &&
                string.IsNullOrEmpty(ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix) &&
                !string.IsNullOrEmpty(Name))
            {
                htmlAttributes["name"] = Name;
            }
            else
            {
                htmlAttributes.Add("name", For.Name);
            }
            TagBuilder tagBuilder;
            switch (InputType)
            {
                case InputType.password:
                    tagBuilder = Generator.GenerateGcdsPassword(
                        ViewContext,
                        modelExplorer,
                        For.Name,
                        setId,
                        htmlAttributes: htmlAttributes);
                    break;

                case InputType.email:
                case InputType.number:
                case InputType.search:
                case InputType.tel:
                case InputType.url:
                case InputType.text:    
                default:
                    tagBuilder = GenerateTextBox(modelExplorer, InputType, setId, htmlAttributes);
                    break;
            }
            if (tagBuilder != null)
            {

                // This TagBuilder contains the primary <input/> element of interest.
                output.MergeAttributes(tagBuilder);


                if (tagBuilder.HasInnerHtml)
                {
                    // Since this is not the "checkbox" special-case, no guarantee that output is a self-closing
                    // element. A later tag helper targeting this element may change output.TagMode.
                    output.Content.AppendHtml(tagBuilder.InnerHtml);
                }
            }
            string inputName = output.Attributes["name"].Value.ToString()!;
            output.Attributes.Add("id", $"gcds-{inputName}");
            if (!ViewContext.ModelState.IsValid)
            {
                if (ViewContext.ModelState.TryGetValue(inputName, out ModelStateEntry? entry))
                {
                    if (entry.ValidationState == ModelValidationState.Invalid)
                    {
                        output.Attributes.Add("error-message", entry.Errors[0].ErrorMessage);
                    }
                }
            }
        }

        private TagBuilder GenerateTextBox(ModelExplorer modelExplorer,  InputType inputType, bool setId, IDictionary<string, object> htmlAttributes)
        {
            htmlAttributes["type"] = inputType;
            return Generator.GenerateGcdsTextBox(
                ViewContext,
                modelExplorer,
                For.Name,
                modelExplorer.Model,
                setId,
                inputType,
                htmlAttributes);
        }

    }
}
