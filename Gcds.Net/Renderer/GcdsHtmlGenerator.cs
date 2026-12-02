using Gcds.Net.Properties;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;

using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Encodings.Web;
using InputType = Gcds.Net.TagHelpers.InputType;

namespace Gcds.Net.Renderer
{
    //public class GcdsHtmlGenerator(IAntiforgery antiforgery, IOptions<MvcViewOptions> optionsAccessor, IModelMetadataProvider metadataProvider, IUrlHelperFactory urlHelperFactory, HtmlEncoder htmlEncoder, ValidationHtmlAttributeProvider validationAttributeProvider) : DefaultHtmlGenerator(antiforgery, optionsAccessor, metadataProvider, urlHelperFactory, htmlEncoder, validationAttributeProvider), IHtmlGenerator, IGcdsHtmlGenerator
    public class GcdsHtmlGenerator(IOptions<MvcViewOptions> optionsAccessor, IModelMetadataProvider metadataProvider, ValidationHtmlAttributeProvider validationAttributeProvider) :  IGcdsHtmlGenerator
    {
        private readonly IModelMetadataProvider _metadataProvider = metadataProvider;
        private readonly FormInputRenderMode _formInputRenderMode = optionsAccessor.Value.HtmlHelperOptions.FormInputRenderMode;
        private readonly ValidationHtmlAttributeProvider _validationAttributeProvider = validationAttributeProvider;
        private static readonly MethodInfo ConvertEnumFromStringMethod = typeof(GcdsHtmlGenerator).GetTypeInfo().GetDeclaredMethod(nameof(ConvertEnumFromString))!;

        public string IdAttributeDotReplacement { get; } = optionsAccessor.Value.HtmlHelperOptions.IdAttributeDotReplacement;

        public TagBuilder GenerateGcdsTextBox(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value, bool setId, InputType inputType, object htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext, nameof(viewContext));

            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);

            TagBuilder tagBuilder = GenerateGcdsInput(viewContext, inputType, modelExplorer, expression, value, useViewData: (modelExplorer == null && value == null),
            setId: setId,
            isExplicitValue: true,
            htmlAttributes: htmlAttributeDictionary!);
            return tagBuilder;

        }

        public TagBuilder GenerateGcdsPassword(ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool setId, object htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);
            return GenerateGcdsInput(
                viewContext,
                InputType.password,
                modelExplorer,
                expression,
                null,
                useViewData: false,
                setId: setId,
                isExplicitValue: true,
                htmlAttributes: htmlAttributeDictionary!);
        }


        protected virtual TagBuilder GenerateGcdsInput(ViewContext viewContext, InputType inputType, ModelExplorer modelExplorer, string expression, object? value, bool useViewData, bool setId, bool isExplicitValue, IDictionary<string, object> htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext, nameof(viewContext));

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);

            if (!IsFullNameValid(fullName, htmlAttributes))
            {
                throw new ArgumentException(
    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
        typeof(IHtmlHelper).FullName,
        nameof(IHtmlHelper.Editor),
        typeof(IHtmlHelper<>).FullName,
        nameof(IHtmlHelper<object>.EditorFor),
        "htmlFieldName"),
    nameof(expression));
            }

            var inputTypeString = GetInputTypeString(inputType);

            var tagBuilder = new TagBuilder("gcds-input");

            tagBuilder.MergeAttributes(htmlAttributes!);
            tagBuilder.MergeAttribute("type", inputTypeString);
            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }
            //var suppliedTypeString = tagBuilder.Attributes["type"];

            CultureInfo culture = CultureInfo.CurrentCulture;
            //if (ShouldUseInvariantFormattingForInputType(suppliedTypeString!, viewContext.Html5DateRenderingMode))
            //{
            //    culture = CultureInfo.InvariantCulture;
            //}
            //else
            //{
            //    culture = CultureInfo.CurrentCulture;
            //}

            var valueParameter = FormatValue(value, culture);

            switch (inputType)
            {
                case InputType.password:
                    if (value != null)
                    {
                        tagBuilder.MergeAttribute("value", valueParameter, isExplicitValue);
                    }

                    break;

                case InputType.text:
                default:

                    string? attributeValue = GetModelStateValue(viewContext, fullName, typeof(string)) as string;
                    attributeValue ??= useViewData ? EvalString(viewContext, expression) : valueParameter;
                    if (!string.IsNullOrWhiteSpace(attributeValue))
                    {
                        tagBuilder.MergeAttribute("value", attributeValue, replaceExisting: isExplicitValue);
                    }

                    break;
            }

            if (setId)
            {
                GcdsNameAndIdProvider.GenerateId(viewContext, tagBuilder, "input-id", fullName, IdAttributeDotReplacement);
            }

            string? labelText = null;
            if (htmlAttributes.TryGetValue("label", out var label))
            {
                labelText = label.ToString()!;
            }
            string? resolvedLabelText = ResolveLabelText(labelText, modelExplorer, expression);
            if (resolvedLabelText != null)
            {
                tagBuilder.MergeAttribute("label", resolvedLabelText);
            }

            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            return tagBuilder;

        }


        public TagBuilder GenerateGcdsSelect(
            ViewContext viewContext,
            ModelExplorer modelExplorer,
            string? optionLabel,
            string expression,
            IEnumerable<SelectListItem> selectList,
            ICollection<string>? currentValues,
            object htmlAttributes,
            bool setId)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);
            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);
            if (!IsFullNameValid(fullName, htmlAttributeDictionary!))
            {
                throw new ArgumentException(
                    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
                        typeof(IHtmlHelper).FullName,
                        nameof(IHtmlHelper.Editor),
                        typeof(IHtmlHelper<>).FullName,
                        nameof(IHtmlHelper<object>.EditorFor),
                        "htmlFieldName"),
                    nameof(expression));
            }

            // If we got a null selectList, try to use ViewData to get the list of items.
            //selectList ??= GetSelectListItems(viewContext, expression);

            modelExplorer ??= ExpressionMetadataProvider.FromStringExpression(expression, viewContext.ViewData, _metadataProvider);

            // Convert each ListItem to an <option> tag and wrap them with <optgroup> if requested.
            var listItemBuilder = GenerateGroupsAndOptions(selectList);

            var tagBuilder = new TagBuilder("gcds-select");
            tagBuilder.InnerHtml.SetHtmlContent(listItemBuilder);
            tagBuilder.MergeAttributes(htmlAttributeDictionary!);
            if (setId)
            {
                GcdsNameAndIdProvider.GenerateId(viewContext, tagBuilder, "select-id", fullName, IdAttributeDotReplacement);
            }
            
            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }

            if (currentValues != null)
            {
                tagBuilder.Attributes.Add("value", currentValues.FirstOrDefault());
            }

            string? labelText = null;
            if (htmlAttributeDictionary!.TryGetValue("label", out var label))
            {
                labelText = label.ToString()!;
            }
            string? resolvedLabelText = ResolveLabelText(labelText, modelExplorer, expression);
            if (resolvedLabelText != null)
            {
                tagBuilder.MergeAttribute("label", resolvedLabelText);
            }

            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            return tagBuilder;
        }

        public TagBuilder GenerateCheckboxes(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);
            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);
            if (!IsFullNameValid(fullName, htmlAttributeDictionary!))
            {
                throw new ArgumentException(
                    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
                        typeof(IHtmlHelper).FullName,
                        nameof(IHtmlHelper.Editor),
                        typeof(IHtmlHelper<>).FullName,
                        nameof(IHtmlHelper<object>.EditorFor),
                        "htmlFieldName"),
                    nameof(expression));
            }
            modelExplorer ??= ExpressionMetadataProvider.FromStringExpression(expression, viewContext.ViewData, _metadataProvider);
            var tagBuilder = new TagBuilder("gcds-checkboxes");
            tagBuilder.MergeAttributes(htmlAttributeDictionary!);
            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }


            string? legendText = null;
            if (htmlAttributeDictionary!.TryGetValue("legend", out var label))
            {
                legendText = label.ToString()!;
            }
            string? resolvedLabelText = ResolveLabelText(legendText, modelExplorer, expression);
            if (resolvedLabelText != null)
            {
                tagBuilder.MergeAttribute("legend", resolvedLabelText);
            }

            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            return tagBuilder;

        }

        public TagBuilder GenerateRadios(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);
            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);
            if (!IsFullNameValid(fullName, htmlAttributeDictionary!))
            {
                throw new ArgumentException(
                    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
                        typeof(IHtmlHelper).FullName,
                        nameof(IHtmlHelper.Editor),
                        typeof(IHtmlHelper<>).FullName,
                        nameof(IHtmlHelper<object>.EditorFor),
                        "htmlFieldName"),
                    nameof(expression));
            }
            modelExplorer ??= ExpressionMetadataProvider.FromStringExpression(expression, viewContext.ViewData, _metadataProvider);
            var tagBuilder = new TagBuilder("gcds-radios");
            tagBuilder.MergeAttributes(htmlAttributeDictionary!);
            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }


            string? legendText = null;
            if (htmlAttributeDictionary!.TryGetValue("legend", out var label))
            {
                legendText = label.ToString()!;
            }
            string? resolvedLabelText = ResolveLabelText(legendText, modelExplorer, expression);
            if (resolvedLabelText != null)
            {
                tagBuilder.MergeAttribute("legend", resolvedLabelText);
            }

            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            return tagBuilder;

        }


        //private static IEnumerable<SelectListItem> GetSelectListItems(ViewContext viewContext, string expression)
        //{
        //    ArgumentNullException.ThrowIfNull(viewContext);

        //    // Method is called only if user did not pass a select list in. They must provide select list items in the
        //    // ViewData dictionary and definitely not as the Model. (Even if the Model datatype were correct, a
        //    // <select> element generated for a collection of SelectListItems would be useless.)
        //    var value = viewContext.ViewData.Eval(expression);

        //    // First check whether above evaluation was successful and did not match ViewData.Model.
        //    if (value == null || value == viewContext.ViewData.Model)
        //    {
        //        throw new InvalidOperationException(ResourceFormat.FormatHtmlHelper_MissingSelectData(
        //            $"IEnumerable<{nameof(SelectListItem)}>",
        //            expression));
        //        //throw new InvalidOperationException("Missing Select data.");
        //    }

        //    // Second check the Eval() call returned a collection of SelectListItems.
        //    if (value is not IEnumerable<SelectListItem> selectList)
        //    {
        //        throw new InvalidOperationException(ResourceFormat.FormatHtmlHelper_WrongSelectDataType(
        //            expression,
        //            value.GetType().FullName,
        //            $"IEnumerable<{nameof(SelectListItem)}>"));
        //        //throw new InvalidOperationException("Wrong Select data type.");
        //    }

        //    return selectList;
        //}



        // Only need a dictionary if htmlAttributes is non-null. TagBuilder.MergeAttributes() is fine with null.
        private static IDictionary<string, object>? GetHtmlAttributeDictionaryOrNull(object htmlAttributes)
        {
            IDictionary<string, object>? htmlAttributeDictionary = null;
            if (htmlAttributes != null)
            {
                htmlAttributeDictionary = htmlAttributes as IDictionary<string, object>;
                htmlAttributeDictionary ??= Microsoft.AspNetCore.Mvc.ViewFeatures.HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes);
            }

            return htmlAttributeDictionary;
        }

        private static bool IsFullNameValid(string fullName, IDictionary<string, object> htmlAttributeDictionary)
        {
            return IsFullNameValid(fullName, htmlAttributeDictionary, fallbackAttributeName: "name");
        }

        private static bool IsFullNameValid(
            string fullName,
            IDictionary<string, object> htmlAttributeDictionary,
            string fallbackAttributeName)
        {
            if (string.IsNullOrEmpty(fullName))
            {
                // fullName==null is normally an error because name="" is not valid in HTML 5.
                if (htmlAttributeDictionary == null)
                {
                    return false;
                }

                // Check if user has provided an explicit name attribute.
                // Generalized a bit because other attributes e.g. data-valmsg-for refer to element names.
                htmlAttributeDictionary.TryGetValue(fallbackAttributeName, out var attributeObject);
                var attributeString = Convert.ToString(attributeObject, CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(attributeString))
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetInputTypeString(InputType inputType)
        {
            return inputType switch
            {
                InputType.email => "email",
                InputType.number => "number",
                InputType.password => "password",
                InputType.search => "search",
                InputType.tel => "tel",
                InputType.url => "url",
                InputType.text => "text",
                _ => "text",
            };
        }


        private static string? ResolveLabelText(string? labelText, ModelExplorer modelExplorer, string? expression)
        {
            var resolvedLabelText = labelText ?? modelExplorer.Metadata.DisplayName ?? modelExplorer.Metadata.PropertyName;
            if (resolvedLabelText == null && expression != null)
            {
                var index = expression.LastIndexOf('.');
                if (index == -1)
                {
                    // Expression does not contain a dot separator.
                    resolvedLabelText = expression;
                }
                else
                {
                    resolvedLabelText = expression[(index + 1)..];
                }
            }
            return resolvedLabelText;
        }


        //private bool ShouldUseInvariantFormattingForInputType(string inputType, Html5DateRenderingMode dateRenderingMode)
        //{
        //    if (_formInputRenderMode == FormInputRenderMode.DetectCultureFromInputType)
        //    {
        //        var isNumberInput =
        //            string.Equals(inputType, "number", StringComparison.OrdinalIgnoreCase) ||
        //            string.Equals(inputType, "range", StringComparison.OrdinalIgnoreCase);

        //        if (isNumberInput)
        //        {
        //            return true;
        //        }

        //        if (dateRenderingMode != Html5DateRenderingMode.CurrentCulture)
        //        {
        //            var isDateInput =
        //                string.Equals(inputType, "date", StringComparison.OrdinalIgnoreCase) ||
        //                string.Equals(inputType, "datetime-local", StringComparison.OrdinalIgnoreCase) ||
        //                string.Equals(inputType, "month", StringComparison.OrdinalIgnoreCase) ||
        //                string.Equals(inputType, "time", StringComparison.OrdinalIgnoreCase) ||
        //                string.Equals(inputType, "week", StringComparison.OrdinalIgnoreCase);

        //            if (isDateInput)
        //            {
        //                return true;
        //            }
        //        }
        //    }

        //    return false;
        //}

        private static string FormatValue(object? value, IFormatProvider formatProvider)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return Convert.ToString(value, formatProvider)!;
            //if (string.IsNullOrEmpty(format))
            //{
            //    return Convert.ToString(value, formatProvider)!;
            //}
            //else
            //{
            //    return string.Format(formatProvider, format, value);
            //}

        }

        internal static object? GetModelStateValue(ViewContext viewContext, string key, Type destinationType)
        {
            if (viewContext.ViewData.ModelState.TryGetValue(key, out var entry) && entry.RawValue != null)
            {
                //return ModelBindingHelper.ConvertTo(entry.RawValue, destinationType, culture: null);
                return ConvertTo(entry.RawValue, destinationType, culture: null);
            }

            return null;
        }


        private static object? ConvertTo(object? value, Type type, CultureInfo? culture)
        {
            ArgumentNullException.ThrowIfNull(type);

            if (value == null)
            {
                // For value types, treat null values as though they were the default value for the type.
                return type.IsValueType ? Activator.CreateInstance(type) : null;
            }

            if (type.IsAssignableFrom(value.GetType()))
            {
                return value;
            }

            var cultureToUse = culture ?? CultureInfo.InvariantCulture;
            return UnwrapPossibleArrayType(value, type, cultureToUse);
        }

        private static object? UnwrapPossibleArrayType(object value, Type destinationType, CultureInfo culture)
        {
            // array conversion results in four cases, as below
            var valueAsArray = value as Array;
            if (destinationType.IsArray)
            {
                var destinationElementType = destinationType.GetElementType()!;
                if (valueAsArray != null)
                {
                    // case 1: both destination + source type are arrays, so convert each element
                    var converted = (IList)Array.CreateInstance(destinationElementType, valueAsArray.Length);
                    for (var i = 0; i < valueAsArray.Length; i++)
                    {
                        converted[i] = ConvertSimpleType(valueAsArray.GetValue(i), destinationElementType, culture);
                    }
                    return converted;
                }
                else
                {
                    // case 2: destination type is array but source is single element, so wrap element in
                    // array + convert
                    var element = ConvertSimpleType(value, destinationElementType, culture);
                    var converted = (IList)Array.CreateInstance(destinationElementType, 1);
                    converted[0] = element;
                    return converted;
                }
            }
            else if (valueAsArray != null)
            {
                // case 3: destination type is single element but source is array, so extract first element + convert
                if (valueAsArray.Length > 0)
                {
                    var elementValue = valueAsArray.GetValue(0);
                    return ConvertSimpleType(elementValue, destinationType, culture);
                }
                else
                {
                    // case 3(a): source is empty array, so can't perform conversion
                    return null;
                }
            }

            // case 4: both destination + source type are single elements, so convert
            return ConvertSimpleType(value, destinationType, culture);
        }

        private static object? ConvertSimpleType(object? value, Type destinationType, CultureInfo culture)
        {
            if (value == null || destinationType.IsAssignableFrom(value.GetType()))
            {
                return value;
            }

            // In case of a Nullable object, we try again with its underlying type.
            destinationType = UnwrapNullableType(destinationType);

            // if this is a user-input value but the user didn't type anything, return no value
            if (value is string valueAsString && string.IsNullOrWhiteSpace(valueAsString))
            {
                return null;
            }

            var converter = TypeDescriptor.GetConverter(destinationType);
            var canConvertFrom = converter.CanConvertFrom(value.GetType());
            if (!canConvertFrom)
            {
                converter = TypeDescriptor.GetConverter(value.GetType());
            }
            if (!(canConvertFrom || converter.CanConvertTo(destinationType)))
            {
                // EnumConverter cannot convert integer, so we verify manually
                if (destinationType.IsEnum &&
                    (value is int ||
                    value is uint ||
                    value is long ||
                    value is ulong ||
                    value is short ||
                    value is ushort ||
                    value is byte ||
                    value is sbyte))
                {
                    return Enum.ToObject(destinationType, value);
                }
                //throw new InvalidOperationException($"No converter exists. {value.GetType()} => {destinationType}");
                throw new InvalidOperationException(ResourceFormat.FormatValueProviderResult_NoConverterExists(value.GetType(), destinationType));
            }

            try
            {
                return canConvertFrom
                    ? converter.ConvertFrom(null, culture, value)
                    : converter.ConvertTo(null, culture, value, destinationType);
            }
            catch (FormatException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (ex.InnerException == null)
                {
                    throw;
                }
                else
                {
                    // TypeConverter throws System.Exception wrapping the FormatException,
                    // so we throw the inner exception.
                    ExceptionDispatchInfo.Capture(ex.InnerException).Throw();

                    // This code is never reached because the previous line will always throw.
                    throw;
                }
            }
        }

        private static Type UnwrapNullableType(Type destinationType)
        {
            return Nullable.GetUnderlyingType(destinationType) ?? destinationType;
        }

        internal static string EvalString(ViewContext viewContext, string key)
        {
            return Convert.ToString(viewContext.ViewData.Eval(key), CultureInfo.CurrentCulture)!;
        }


        public IHtmlContent GenerateGroupsAndOptions(IEnumerable<SelectListItem> selectList)
        {
            if (selectList is not IList<SelectListItem> itemsList)
            {
                itemsList = selectList.ToList();
            }

            var count = itemsList.Count;

            // Short-circuit work below if there's nothing to add.
            if (count == 0)
            {
                return HtmlString.Empty;
            }

            var listItemBuilder = new HtmlContentBuilder(count);

            // Group items in the SelectList if requested.
            // The worst case complexity of this algorithm is O(number of groups*n).
            // If there aren't any groups, it is O(n) where n is number of items in the list.
            var optionGenerated = new bool[itemsList.Count];
            for (var i = 0; i < itemsList.Count; i++)
            {
                if (!optionGenerated[i])
                {
                    var item = itemsList[i];
                    var optGroup = item.Group;
                    if (optGroup != null)
                    {
                        var groupBuilder = new TagBuilder("optgroup");
                        if (optGroup.Name != null)
                        {
                            groupBuilder.MergeAttribute("label", optGroup.Name);
                        }

                        if (optGroup.Disabled)
                        {
                            groupBuilder.MergeAttribute("disabled", "disabled");
                        }

                        groupBuilder.InnerHtml.AppendLine();

                        for (var j = i; j < itemsList.Count; j++)
                        {
                            var groupItem = itemsList[j];

                            if (!optionGenerated[j] &&
                                object.ReferenceEquals(optGroup, groupItem.Group))
                            {
                                groupBuilder.InnerHtml.AppendLine(GenerateOption(groupItem));
                                optionGenerated[j] = true;
                            }
                        }

                        listItemBuilder.AppendLine(groupBuilder);
                    }
                    else
                    {
                        listItemBuilder.AppendLine(GenerateOption(item));
                        optionGenerated[i] = true;
                    }
                }
            }

            return listItemBuilder;
        }

        //private static IHtmlContent GenerateOption(SelectListItem item)
        //{
        //    //var selected = item.Selected;

        //    var tagBuilder = GenerateOption(item, item.Text);//, selected);
        //    return tagBuilder;
        //}

        internal static TagBuilder GenerateOption(SelectListItem item)//, string text)//, bool selected)
        {
            var tagBuilder = new TagBuilder("option");
            tagBuilder.InnerHtml.SetContent(item.Text);

            if (item.Value != null)
            {
                tagBuilder.Attributes["value"] = item.Value;
            }

            //if (selected)
            //{
            //    tagBuilder.Attributes["selected"] = "selected";
            //}

            if (item.Disabled)
            {
                tagBuilder.Attributes["disabled"] = "disabled";
            }

            return tagBuilder;
        }

        public TagBuilder GenerateGcdsDateInput(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value, IDictionary<string, object> htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext, nameof(viewContext));

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);

            if (!IsFullNameValid(fullName, htmlAttributes))
            {
                throw new ArgumentException(
                    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
                        typeof(IHtmlHelper).FullName,
                        nameof(IHtmlHelper.Editor),
                        typeof(IHtmlHelper<>).FullName,
                        nameof(IHtmlHelper<object>.EditorFor),
                        "htmlFieldName"),
                    nameof(expression));
            }

            var tagBuilder = new TagBuilder("gcds-date-input");

            tagBuilder.MergeAttributes(htmlAttributes!);
            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }

            CultureInfo culture = CultureInfo.CurrentCulture;
            //if (ShouldUseInvariantFormattingForInputType("text", viewContext.Html5DateRenderingMode))
            //{
            //    culture = CultureInfo.InvariantCulture;
            //}
            //else
            //{
            //    culture = CultureInfo.CurrentCulture;
            //}
            bool useViewData = false;
            bool isExplicitValue = true;
            var valueParameter = FormatValue(value, culture);

            string? attributeValue = GetModelStateValue(viewContext, fullName, typeof(string)) as string;
            attributeValue ??= useViewData ? EvalString(viewContext, expression) : valueParameter;
            if (!string.IsNullOrWhiteSpace(attributeValue))
            {
                tagBuilder.MergeAttribute("value", attributeValue, replaceExisting: isExplicitValue);
            }

            string? legendText = null;
            if (htmlAttributes.TryGetValue("legend", out var legend))
            {
                legendText = legend.ToString()!;
            }
            string? resolvedLegendText = ResolveLabelText(legendText, modelExplorer, expression);
            if (resolvedLegendText != null)
            {
                tagBuilder.MergeAttribute("legend", resolvedLegendText);
            }

            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            return tagBuilder;
        }

        public TagBuilder GenerateTextArea(ViewContext viewContext, ModelExplorer modelExplorer, string expression, int rows, int columns, object htmlAttributes)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            if (rows < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), Resources.HtmlHelper_TextAreaParameterOutOfRange);
            }

            if (columns < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columns),
                    Resources.HtmlHelper_TextAreaParameterOutOfRange);
            }

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);
            var htmlAttributeDictionary = GetHtmlAttributeDictionaryOrNull(htmlAttributes);
            if (!IsFullNameValid(fullName, htmlAttributeDictionary!))
            {
                throw new ArgumentException(
                    ResourceFormat.FormatHtmlGenerator_FieldNameCannotBeNullOrEmpty(
                        typeof(IHtmlHelper).FullName,
                        nameof(IHtmlHelper.Editor),
                        typeof(IHtmlHelper<>).FullName,
                        nameof(IHtmlHelper<object>.EditorFor),
                        "htmlFieldName"),
                    nameof(expression));
            }

            viewContext.ViewData.ModelState.TryGetValue(fullName, out var entry);

            var value = string.Empty;
            if (entry != null && entry.AttemptedValue != null)
            {
                value = entry.AttemptedValue;
            }
            else if (modelExplorer.Model != null)
            {
                value = modelExplorer.Model.ToString();
            }

            var tagBuilder = new TagBuilder("gcds-textarea");
            GcdsNameAndIdProvider.GenerateId(viewContext, tagBuilder, "textarea-id", fullName, IdAttributeDotReplacement);
            tagBuilder.MergeAttributes(htmlAttributeDictionary!, replaceExisting: true);
            if (rows > 0)
            {
                tagBuilder.MergeAttribute("rows", rows.ToString(CultureInfo.InvariantCulture), replaceExisting: true);
            }

            if (columns > 0)
            {
                tagBuilder.MergeAttribute(
                    "cols",
                    columns.ToString(CultureInfo.InvariantCulture),
                    replaceExisting: true);
            }

            if (!string.IsNullOrEmpty(fullName))
            {
                tagBuilder.MergeAttribute("name", fullName, replaceExisting: true);
            }

            string? labelText = null;
            if (htmlAttributeDictionary!.TryGetValue("label", out var label))
            {
                labelText = label.ToString()!;
            }
            string? resolvedLabelText = ResolveLabelText(labelText, modelExplorer, expression);
            if (resolvedLabelText != null)
            {
                tagBuilder.MergeAttribute("label", resolvedLabelText);
            }

            //AddPlaceholderAttribute(viewContext.ViewData, tagBuilder, modelExplorer, expression);
            //AddMaxLengthAttribute(viewContext.ViewData, tagBuilder, modelExplorer, expression);
            AddValidationAttributes(viewContext, tagBuilder, modelExplorer, expression);

            if (!string.IsNullOrEmpty(value))
            {
                tagBuilder.Attributes.Add("value", value);
            }
            return tagBuilder;
        }

        /// <summary>
        /// Adds validation attributes to the <paramref name="tagBuilder" /> if client validation
        /// is enabled.
        /// </summary>
        /// <param name="viewContext">A <see cref="ViewContext"/> instance for the current scope.</param>
        /// <param name="tagBuilder">A <see cref="TagBuilder"/> instance.</param>
        /// <param name="modelExplorer">The <see cref="ModelExplorer"/> for the <paramref name="expression"/>.</param>
        /// <param name="expression">Expression name, relative to the current model.</param>
        protected virtual void AddValidationAttributes(
            ViewContext viewContext,
            TagBuilder tagBuilder,
            ModelExplorer modelExplorer,
            string expression)
        {
            modelExplorer ??= ExpressionMetadataProvider.FromStringExpression(
                expression,
                viewContext.ViewData,
                _metadataProvider);

            _validationAttributeProvider.AddAndTrackValidationAttributes(
                viewContext,
                modelExplorer,
                expression,
                tagBuilder.Attributes);
        }


        public virtual ICollection<string>? GetCurrentValues(ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool allowMultiple)
        {
            ArgumentNullException.ThrowIfNull(viewContext);

            var fullName = GcdsNameAndIdProvider.GetFullHtmlFieldName(viewContext, expression);
            var type = allowMultiple ? typeof(string[]) : typeof(string);
            var rawValue = GetModelStateValue(viewContext, fullName, type);

            // If ModelState did not contain a current value, fall back to ViewData- or ModelExplorer-supplied value.
            if (rawValue == null)
            {
                if (modelExplorer == null)
                {
                    // Html.DropDownList() and Html.ListBox() helper case.
                    rawValue = viewContext.ViewData.Eval(expression);
                    if (rawValue is IEnumerable<SelectListItem>)
                    {
                        // This ViewData item contains the fallback selectList collection for GenerateSelect().
                        // Do not try to use this collection.
                        rawValue = null;
                    }
                }
                else
                {
                    // <select/>, Html.DropDownListFor() and Html.ListBoxFor() helper case. Do not use ViewData.
                    rawValue = modelExplorer.Model;
                }

                if (rawValue == null)
                {
                    return null;
                }
            }

            // Convert raw value to a collection.
            IEnumerable? rawValues;
            if (allowMultiple)
            {
                rawValues = rawValue as IEnumerable;
                if (rawValues == null || rawValues is string)
                {
                    throw new InvalidOperationException(
                        ResourceFormat.FormatHtmlHelper_SelectExpressionNotEnumerable(nameof(expression)));
                }
            }
            else
            {
                rawValues = new[] { rawValue };
            }

            modelExplorer ??= ExpressionMetadataProvider.FromStringExpression(expression, viewContext.ViewData, _metadataProvider);
            var metadata = modelExplorer.Metadata;
            if (allowMultiple && metadata.IsEnumerableType)
            {
                metadata = metadata.ElementMetadata;
            }

            var enumNames = metadata!.EnumNamesAndValues;
            var isTargetEnum = metadata.IsEnum;

            // Logic below assumes isTargetEnum and enumNames are consistent. Confirm that expectation is met.
            Debug.Assert(isTargetEnum ^ enumNames == null);

            var innerType = metadata.UnderlyingOrModelType;

            // Convert raw value collection to strings.
            var currentValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var value in rawValues)
            {
                // Add original or converted string.
                var stringValue = (value as string) ?? Convert.ToString(value, CultureInfo.CurrentCulture);

                // Do not add simple names of enum properties here because whitespace isn't relevant for their binding.
                // Will add matching names just below.
                if (enumNames == null || !enumNames.ContainsKey(stringValue!.Trim()))
                {
                    currentValues.Add(stringValue!);
                }

                // Remainder handles isEnum cases. Convert.ToString() returns field names for enum values but select
                // list may (well, should) contain integer values.
                var enumValue = value as Enum;
                if (isTargetEnum && enumValue == null && value != null)
                {
                    var valueType = value.GetType();
                    if (typeof(long).IsAssignableFrom(valueType) || typeof(ulong).IsAssignableFrom(valueType))
                    {
                        // E.g. user added an int to a ViewData entry and called a string-based HTML helper.
                        enumValue = ConvertEnumFromInteger(value, innerType);
                    }
                    else if (!string.IsNullOrEmpty(stringValue))
                    {
                        // E.g. got a string from ModelState.
                        var methodInfo = ConvertEnumFromStringMethod.MakeGenericMethod(innerType);
                        enumValue = (Enum)methodInfo.Invoke(obj: null, parameters: [stringValue])!;
                    }
                }

                if (enumValue != null)
                {
                    // Add integer value.
                    var integerString = enumValue.ToString("d");
                    currentValues.Add(integerString);

                    // isTargetEnum may be false when raw value has a different type than the target e.g. ViewData
                    // contains enum values and property has type int or string.
                    if (isTargetEnum)
                    {
                        // Add all simple names for this value.
                        var matchingNames = enumNames!
                            .Where(kvp => string.Equals(integerString, kvp.Value, StringComparison.Ordinal))
                            .Select(kvp => kvp.Key);
                        foreach (var name in matchingNames)
                        {
                            currentValues.Add(name);
                        }
                    }
                }
            }

            return currentValues;
        }

        private static object? ConvertEnumFromString<TEnum>(string value) where TEnum : struct
        {
            if (Enum.TryParse(value, out TEnum enumValue))
            {
                return enumValue;
            }

            // Do not return default(TEnum) when parse was unsuccessful.
            return null;
        }

        private static Enum? ConvertEnumFromInteger(object value, Type targetType)
        {
            try
            {
                return (Enum)Enum.ToObject(targetType, value);
            }
            catch (Exception exception)
            when (exception is FormatException || exception.InnerException is FormatException)
            {
                // The integer was too large for this enum type.
                return null;
            }
        }

    }
}
