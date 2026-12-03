using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Gcds.Net.Renderer
{
    public interface IGcdsHtmlGenerator //: IHtmlGenerator
    {
        TagBuilder GenerateGcdsCheckboxes(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object htmlAttributes);
        TagBuilder GenerateGcdsRadios(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object htmlAttributes);
        TagBuilder GenerateGcdsPassword(ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool setId, object htmlAttributes);
        TagBuilder GenerateGcdsSelect(ViewContext viewContext, ModelExplorer modelExplorer, string? optionLabel, string expression, IEnumerable<SelectListItem> selectList, ICollection<string>? currentValues, object htmlAttributes, bool setId);
        TagBuilder GenerateGcdsTextBox(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value, bool setId, TagHelpers.InputType inputType, object htmlAttributes);
        TagBuilder GenerateGcdsDateInput(ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value, IDictionary<string, object> htmlAttributes);
        TagBuilder GenerateGcdsTextArea(ViewContext viewContext, ModelExplorer modelExplorer, string expression, int? rows, int? columns, bool setId, object htmlAttributes);
        /// <summary>
        /// Generates &lt;optgroup&gt; and &lt;option&gt; elements.
        /// </summary>
        /// <param name="optionLabel">Optional text for a default empty &lt;option&gt; element.</param>
        /// <param name="selectList">
        /// A collection of <see cref="SelectListItem"/> objects used to generate &lt;optgroup&gt; and &lt;option&gt;
        /// elements.
        /// </param>
        /// <returns>
        /// An <see cref="IHtmlContent"/> instance for &lt;optgroup&gt; and &lt;option&gt; elements.
        /// </returns>
        IHtmlContent GenerateGroupsAndOptions(IEnumerable<SelectListItem> selectList);

        /// <summary>
        /// Gets the collection of current values for the given <paramref name="expression"/>.
        /// </summary>
        /// <param name="viewContext">A <see cref="ViewContext"/> instance for the current scope.</param>
        /// <param name="modelExplorer">
        /// <see cref="ModelExplorer"/> for the <paramref name="expression"/>. If <c>null</c>, calculates the
        /// <paramref name="expression"/> result using <see cref="ViewDataDictionary.Eval(string)"/>.
        /// </param>
        /// <param name="expression">Expression name, relative to the current model.</param>
        /// <param name="allowMultiple">
        /// If <c>true</c>, require a collection <paramref name="expression"/> result. Otherwise, treat result as a
        /// single value.
        /// </param>
        /// <returns>
        /// <para>
        /// <c>null</c> if no <paramref name="expression"/> result is found. Otherwise a
        /// <see cref="ICollection{String}"/> containing current values for the given
        /// <paramref name="expression"/>.
        /// </para>
        /// <para>
        /// Converts the <paramref name="expression"/> result to a <see cref="string"/>. If that result is an
        /// <see cref="System.Collections.IEnumerable"/> type, instead converts each item in the collection and returns
        /// them separately.
        /// </para>
        /// <para>
        /// If the <paramref name="expression"/> result or the element type is an <see cref="System.Enum"/>, returns a
        /// <see cref="string"/> containing the integer representation of the <see cref="System.Enum"/> value as well
        /// as all <see cref="System.Enum"/> names for that value. Otherwise returns the default <see cref="string"/>
        /// conversion of the value.
        /// </para>
        /// </returns>
        /// <remarks>
        /// See <see cref="M:GenerateSelect"/> for information about how the return value may be used.
        /// </remarks>
        ICollection<string>? GetCurrentValues(ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool allowMultiple);

    }
}