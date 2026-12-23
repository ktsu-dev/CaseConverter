// Copyright (c) 2023-2026 ktsu-dev contributors

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ktsu.CaseConverter.Test")]

namespace ktsu.CaseConverter;

using System.Globalization;
using System.Text;

/// <summary>
/// Provides extension methods for converting strings between different cases.
/// </summary>
public static partial class CaseConverter
{
	/// <summary>
	/// Returns the number of UTF-16 code units making up the code point at <paramref name="index"/>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns>2 for a surrogate pair, otherwise 1.</returns>
	private static int CodePointLength(string input, int index) => char.IsSurrogatePair(input, index) ? 2 : 1;

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a decimal digit, a letter number,
	/// such as the Roman numeral <c>"Ⅻ"</c> (U+216B), or an other number, such as the subscript <c>"₂"</c>,
	/// the superscript <c>"²"</c>, the circled <c>"①"</c> or the fraction <c>"½"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is in category Nd, Nl or No; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// A letter number is neither a letter nor a digit to <see cref="char"/>, so it used to be replaced with
	/// a space and deleted: <c>"chapter Ⅻ".ToPascalCase()</c> gave <c>"Chapter"</c> and <c>"Ⅻ".ToSnakeCase()</c>
	/// gave <c>""</c>. It is a numeral, so every converter treats it as one: it is kept, and a word breaks
	/// before it the same way it breaks before a digit. Its case is still mapped, so snake_case writes
	/// <c>"ⅻ"</c> and MACRO_CASE <c>"Ⅻ"</c>. An other number was deleted the same way (<c>"H₂O".ToSnakeCase()</c>
	/// gave <c>"h_o"</c>, and <c>"area_m²"</c> collided with <c>"area_m"</c>), so it is treated as one too.
	/// </remarks>
	private static bool IsNumberCharacter(string input, int index) =>
		char.IsDigit(input, index) || CharUnicodeInfo.GetUnicodeCategory(input, index) is UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a letter or a number character.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is a letter or <see cref="IsNumberCharacter"/> holds; otherwise, <c>false</c>.</returns>
	private static bool IsLetterOrNumberCharacter(string input, int index) =>
		char.IsLetter(input, index) || IsNumberCharacter(input, index);

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is part of the letter before it: a
	/// combining mark, such as a Devanagari vowel sign or the U+0301 accent of a decomposed <c>"é"</c>, or a
	/// format character inside a word.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns>
	/// <c>true</c> if the code point is a non-spacing, spacing combining or enclosing mark, or a format
	/// character inside a word; otherwise, <c>false</c>.
	/// </returns>
	/// <remarks>See <see cref="IsFormatCharacterWithinWord"/> for which format characters count.</remarks>
	private static bool IsCombiningMark(string input, int index) =>
		IsMark(input, index) || IsFormatCharacterWithinWord(input, index);

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a non-spacing, spacing combining or
	/// enclosing mark.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is a mark; otherwise, <c>false</c>.</returns>
	private static bool IsMark(string input, int index) =>
		CharUnicodeInfo.GetUnicodeCategory(input, index) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

	/// <summary>
	/// Determines whether the character at <paramref name="index"/> is a format character with a letter on
	/// each side, such as the zero-width non-joiner of Persian <c>"میخواهم"</c>, the zero-width joiner of a
	/// Devanagari conjunct or a soft hyphen.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the character to test.</param>
	/// <returns><c>true</c> if the character belongs to the word around it; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// These characters change how a word joins or hyphenates, not where it ends, so turning one into a
	/// separator split a word where the reader sees none. The letter before may carry combining marks, as the
	/// virama of <c>"क्‍ष"</c> does. The zero-width space (U+200B) is left out because it marks a word break.
	/// Only a single UTF-16 code unit counts, so <see cref="TitleCaseKeepingTypographicApostrophes"/> can swap
	/// it out and back at the same index.
	/// </remarks>
	private static bool IsFormatCharacterWithinWord(string input, int index)
	{
		if (index <= 0 || index + 1 >= input.Length || input[index] == '\u200B' || char.IsSurrogate(input[index])
			|| char.GetUnicodeCategory(input[index]) != UnicodeCategory.Format)
		{
			return false;
		}

		int previousStart = index - (index >= 2 && char.IsSurrogatePair(input, index - 2) ? 2 : 1);
		while (previousStart > 0 && IsMark(input, previousStart))
		{
			previousStart -= previousStart >= 2 && char.IsSurrogatePair(input, previousStart - 2) ? 2 : 1;
		}

		return char.IsLetter(input, previousStart) && char.IsLetter(input, index + 1);
	}

	/// <summary>
	/// Returns the index of the code point that the combining marks ending at <paramref name="index"/>
	/// attach to.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of a code point.</param>
	/// <returns>
	/// The index of the nearest code point at or before <paramref name="index"/> that is not a combining
	/// mark, or the index of the first code point if every one up to <paramref name="index"/> is a mark.
	/// </returns>
	private static int SkipBackOverCombiningMarks(string input, int index)
	{
		while (index > 0 && IsCombiningMark(input, index))
		{
			index -= index >= 2 && char.IsSurrogatePair(input, index - 2) ? 2 : 1;
		}

		return index;
	}

	/// <summary>
	/// Returns the index of the first code point at or after <paramref name="index"/> that is not a
	/// combining mark, so that a decomposed accent is looked past to the letter after it.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index to start from, which may be past the end.</param>
	/// <returns>The index found, or the length of <paramref name="input"/> if there is none.</returns>
	private static int SkipOverCombiningMarks(string input, int index)
	{
		while (index < input.Length && IsCombiningMark(input, index))
		{
			index += CodePointLength(input, index);
		}

		return index;
	}

	/// <summary>
	/// Converts <paramref name="input"/> to uppercase with the invariant mapping, and also maps <c>"ı"</c> (U+0131) to <c>"I"</c>.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>The uppercase string.</returns>
	/// <remarks>
	/// The invariant mapping deliberately leaves the dotless <c>"ı"</c> alone, which would leave a lowercase
	/// letter in MACRO_CASE and PascalCase output. <c>"I"</c> is its Unicode simple uppercase mapping. A
	/// culture's <see cref="TextInfo"/> is not used, because its result depends on the ICU data installed.
	/// </remarks>
	private static string ToUpperInvariantFull(string input) => input.ToUpperInvariant().Replace('\u0131', 'I');

	/// <summary>
	/// Converts <paramref name="input"/> to lowercase with the invariant mapping, and also maps <c>"İ"</c> (U+0130)
	/// to <c>"i"</c> and a word-final <c>"Σ"</c> to <c>"ς"</c>.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>The lowercase string.</returns>
	/// <remarks>
	/// The invariant mapping deliberately leaves the dotted <c>"İ"</c> alone, which would leave an uppercase
	/// letter in snake_case, kebab-case and camelCase output. <c>"i"</c> is its Unicode simple lowercase mapping.
	/// </remarks>
	private static string ToLowerInvariantFull(string input) => ToLowerInvariantWithFinalSigma(input).Replace('\u0130', 'i');

	/// <summary>
	/// Converts <paramref name="input"/> to lowercase with the invariant mapping, except that a word-final
	/// <c>"Σ"</c> (U+03A3) becomes the final sigma <c>"ς"</c> (U+03C2) rather than <c>"σ"</c> (U+03C3).
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>The lowercase string.</returns>
	/// <remarks>
	/// This is the <c>Final_Sigma</c> condition of Unicode's full lowercase mapping, which the invariant
	/// (simple) mapping does not apply: a <c>"Σ"</c> becomes <c>"ς"</c> when a cased letter comes before it and
	/// none comes after it, skipping case-ignorable characters such as combining marks and apostrophes. So
	/// <c>"ΛΟΓΟΣ"</c> becomes <c>"λογος"</c>, while a lone <c>"Σ"</c> and the first <c>"Σ"</c> of
	/// <c>"ΣΑΣ"</c> still become <c>"σ"</c>.
	/// </remarks>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Lowercasing is the point of this method.")]
	private static string ToLowerInvariantWithFinalSigma(string input)
	{
		string lowered = input.ToLowerInvariant();

#if NETSTANDARD2_0
		if (input.IndexOf('\u03A3') < 0)
#else
		if (!input.Contains('\u03A3', StringComparison.Ordinal))
#endif
		{
			return lowered;
		}

		// The invariant mapping is char for char, so an index into the input is an index into the output.
		char[] chars = lowered.ToCharArray();

		for (int i = 0; i < input.Length; i++)
		{
			if (input[i] == '\u03A3' && IsCasedLetterBefore(input, i) && !IsCasedLetterAfter(input, i))
			{
				chars[i] = '\u03C2';
			}
		}

		return new string(chars);
	}

	/// <summary>
	/// Returns whether a cased letter comes before <paramref name="index"/>, skipping case-ignorable characters.
	/// </summary>
	/// <param name="input">The string to search.</param>
	/// <param name="index">The index to search back from.</param>
	/// <returns><see langword="true"/> if the nearest character before <paramref name="index"/> that is not case-ignorable is a cased letter.</returns>
	private static bool IsCasedLetterBefore(string input, int index)
	{
		for (int i = index - 1; i >= 0; i--)
		{
			if (!IsCaseIgnorable(input[i]))
			{
				return IsCasedLetter(input[i]);
			}
		}

		return false;
	}

	/// <summary>
	/// Returns whether a cased letter comes after <paramref name="index"/>, skipping case-ignorable characters.
	/// </summary>
	/// <param name="input">The string to search.</param>
	/// <param name="index">The index to search forward from.</param>
	/// <returns><see langword="true"/> if the nearest character after <paramref name="index"/> that is not case-ignorable is a cased letter.</returns>
	private static bool IsCasedLetterAfter(string input, int index)
	{
		for (int i = index + 1; i < input.Length; i++)
		{
			if (!IsCaseIgnorable(input[i]))
			{
				return IsCasedLetter(input[i]);
			}
		}

		return false;
	}

	/// <summary>
	/// Returns whether <paramref name="c"/> is an uppercase, lowercase or titlecase letter.
	/// </summary>
	/// <param name="c">The character to test.</param>
	/// <returns><see langword="true"/> if <paramref name="c"/> is a cased letter.</returns>
	private static bool IsCasedLetter(char c) => char.GetUnicodeCategory(c) is
		UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter;

	/// <summary>
	/// Returns whether <paramref name="c"/> is case-ignorable in the Unicode sense: a mark, format character,
	/// modifier, or one of the word-internal punctuation marks such as an apostrophe.
	/// </summary>
	/// <param name="c">The character to test.</param>
	/// <returns><see langword="true"/> if <paramref name="c"/> is case-ignorable.</returns>
	private static bool IsCaseIgnorable(char c) =>
		c is '\'' or '\u2019' or '.' or ':' or '\u00B7' ||
		char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark
			or UnicodeCategory.Format or UnicodeCategory.ModifierLetter or UnicodeCategory.ModifierSymbol;

	/// <summary>
	/// Replaces every code point that is not a Unicode letter, combining mark or decimal digit with a
	/// space, except that an apostrophe between two letters is dropped.
	/// </summary>
	/// <param name="input">The string to process.</param>
	/// <returns>A new string with each non-alphanumeric code point replaced by a space.</returns>
	/// <remarks>
	/// This walks by code point rather than by UTF-16 code unit. The regex this replaces
	/// (<c>[^\p{L}0-9]</c>) matched per code unit, and a surrogate code unit is categorised as
	/// <see cref="UnicodeCategory.Surrogate"/> rather than as a letter — so each half of a
	/// surrogate pair matched and letters outside the Basic Multilingual Plane were silently
	/// deleted instead of preserved.
	/// <para>
	/// A combining mark is part of the letter it follows, so the vowel signs of scripts such as
	/// Devanagari and the accents of decomposed (NFD) Latin text are kept. A decimal digit from any
	/// script, such as Arabic-Indic <c>"١٢٣"</c>, is kept like an ASCII digit. A mark whose base was
	/// replaced with a space is dropped with it, so the variation selector of an emoji such as
	/// <c>"⚠️"</c> does not survive as an invisible word of its own, while the marks of a keycap such as
	/// <c>"1️⃣"</c> stay with its digit.
	/// </para>
	/// <para>
	/// An apostrophe (<c>'</c> or U+2019) between two letters is part of the word, as in
	/// <c>"don't"</c> or <c>"o'neil"</c>, so it is dropped rather than turned into a separator. This
	/// keeps <c>"don't stop"</c> as two words, matching <see cref="ToTitleCase(string)"/>. An
	/// apostrophe anywhere else, such as a leading or trailing quote, still separates words.
	/// </para>
	/// <para>
	/// When the apostrophe follows a capital and every letter after it is lowercase, as in
	/// <c>"CEO's"</c>, those letters are uppercased. Dropping the apostrophe alone would leave
	/// <c>"CEOs"</c>, which <see cref="SplitOnCaseChange(string)"/> reads as an acronym followed by a
	/// capitalised word and splits into <c>"CE Os"</c>. <c>"CEOS"</c> is one all-caps word, which every
	/// converter then normalizes the same way as <c>"CEO"</c>.
	/// </para>
	/// <para>
	/// Otherwise, a capital straight after the apostrophe is lowercased when the letters around it are
	/// lowercase, as in <c>"O'Neil"</c> or <c>"Don'T"</c>. Dropping the apostrophe alone would leave
	/// <c>"ONeil"</c>, which <see cref="SplitOnCaseChange(string)"/> splits into <c>"O Neil"</c>, so
	/// <c>"O'Neil"</c> would convert differently from <c>"o'neil"</c> and <c>"O'NEIL"</c>.
	/// </para>
	/// <para>
	/// The mirror case lowercases the whole run of capitals after the apostrophe when the letter before it
	/// is lowercase, as in <c>"o'NEIL"</c> or <c>"l'API"</c>. Otherwise <c>"oNEIL"</c> would split into
	/// <c>"o NEIL"</c>, although <c>"o'neil"</c> and <c>"O'NEIL"</c> both stay one word.
	/// </para>
	/// </remarks>
	private static string ReplaceNonAlphaNumericWithSpace(string input)
	{
		StringBuilder builder = new(input.Length);
		int previousStart = -1;
		bool uppercaseSuffix = false;
		bool lowercaseSuffix = false;
		bool lowercaseNextLetter = false;
		bool hasBase = false;

		for (int i = 0; i < input.Length;)
		{
			int length = CodePointLength(input, i);
			int nextStart = i + length;

			if (char.IsLetter(input, i))
			{
#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
				string letter = input.Substring(i, length);
#pragma warning restore IDE0057
#else
				string letter = input[i..nextStart];
#endif
				builder.Append(CaseLetter(letter, lowercaseNextLetter || lowercaseSuffix, uppercaseSuffix));
				lowercaseNextLetter = false;
				hasBase = true;
			}
			else if (IsCombiningMark(input, i))
			{
				AppendMarkIfItHasABase(builder, input, i, length, hasBase);
			}
			else if (IsApostropheWithinWord(input, previousStart, i, nextStart))
			{
				(uppercaseSuffix, lowercaseSuffix, lowercaseNextLetter) =
					CaseSuffixAfterApostrophe(input, builder, previousStart, nextStart, uppercaseSuffix, lowercaseSuffix);
			}
			else
			{
				hasBase = IsNumberCharacter(input, i);
				if (hasBase)
				{
					builder.Append(input, i, length);
				}
				else
				{
					builder.Append(' ');
				}

				uppercaseSuffix = false;
				lowercaseSuffix = false;
			}

			previousStart = i;
			i = nextStart;
		}

		return builder.ToString();
	}

	/// <summary>
	/// Decides how the letters after an in-word apostrophe are cased, so that dropping the apostrophe does
	/// not split the word, and returns the new state for <see cref="ReplaceNonAlphaNumericWithSpace"/>.
	/// </summary>
	/// <param name="input">The string being processed.</param>
	/// <param name="builder">The output so far, ending with the letter before the apostrophe.</param>
	/// <param name="previousStart">The index of the code point before the apostrophe.</param>
	/// <param name="nextStart">The index of the code point after the apostrophe.</param>
	/// <param name="uppercaseSuffix">Whether the letters before the apostrophe were being uppercased.</param>
	/// <param name="lowercaseSuffix">Whether the letters before the apostrophe were being lowercased.</param>
	/// <returns>Whether to uppercase the suffix, lowercase it, and lowercase just its first letter.</returns>
	private static (bool UppercaseSuffix, bool LowercaseSuffix, bool LowercaseNextLetter) CaseSuffixAfterApostrophe(
		string input, StringBuilder builder, int previousStart, int nextStart, bool uppercaseSuffix, bool lowercaseSuffix)
	{
		// "CEOs've": with the apostrophe gone, "CEOsve" would split before the "O", because an "s" with
		// more lowercase after it is no plural, and "CEOsVE" the same way. Uppercasing the "s" and the
		// contraction joins them to the acronym, as "CEO's" becomes "CEOS".
		if (!uppercaseSuffix && !lowercaseSuffix && IsPluralAcronymEndingAt(input, previousStart)
			&& (AreLettersFromIndexLowercase(input, nextStart) || AreLettersFromIndexUppercase(input, nextStart)))
		{
			builder[^1] = 'S';
			return (true, false, false);
		}

		int previousLetterStart = SkipBackOverCombiningMarks(input, previousStart);
		bool uppercase = UppercasesSuffix(input, previousLetterStart, nextStart, uppercaseSuffix, lowercaseSuffix);
		// A run that is already being lowercased (the "NEIL" of "o'NEIL'S") counts as lowercase, so an
		// all-caps suffix after it is lowercased too rather than splitting off as a word of its own.
		// So is an all-caps suffix after a single capital that follows a digit or a caseless letter
		// (the "S" of "4K'S"), which then splits off with that capital as the lowercase "4K's" does (#174).
		bool lowercase = (lowercaseSuffix && AreLettersFromIndexUppercase(input, nextStart))
			|| IsCapitalRunAfterLowercaseLetter(input, previousLetterStart, nextStart)
			|| (char.IsUpper(input, previousLetterStart)
				&& IsSingleCapitalAfterDigitOrCaselessLetter(input, previousLetterStart)
				&& AreLettersFromIndexUppercase(input, nextStart));
		bool lowercaseNextLetter = !uppercase && IsCapitalAfterApostropheInLowercaseContext(input, previousLetterStart, nextStart);
		return (uppercase, lowercase, lowercaseNextLetter);
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is the plural <c>"s"</c> of an acronym:
	/// a lowercase <c>"s"</c> straight after at least two capitals, as in <c>"CEOs"</c> or <c>"DJs"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the code point to test.</param>
	/// <returns><c>true</c> if the code point is <c>"s"</c> after a run of two or more capitals; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// One capital is not enough, since <c>"Ms"</c> or <c>"Its"</c> never split: only an acronym run has a
	/// tail that <see cref="SplitOnCaseChange(string)"/> can break before.
	/// </remarks>
	private static bool IsPluralAcronymEndingAt(string input, int index)
	{
		if (input[index] != 's')
		{
			return false;
		}

		int capitals = 0;
		for (int i = index; i > 0 && capitals < 2;)
		{
			int previous = i - 1;
			if (previous > 0 && char.IsLowSurrogate(input[previous]) && char.IsHighSurrogate(input[previous - 1]))
			{
				previous--;
			}

			if (!char.IsUpper(input, previous))
			{
				break;
			}

			capitals++;
			i = previous;
		}

		return capitals >= 2;
	}

	/// <summary>
	/// Appends a combining mark, unless the letter or digit it would belong to was replaced with a space.
	/// </summary>
	/// <param name="builder">The output being built.</param>
	/// <param name="input">The string being converted.</param>
	/// <param name="index">The index of the mark.</param>
	/// <param name="length">The mark's length in UTF-16 code units.</param>
	/// <param name="hasBase">Whether the code point the mark follows was kept.</param>
	/// <remarks>
	/// Without a base, the variation selector of an emoji such as <c>"⚠️"</c> would survive as an invisible
	/// word of its own.
	/// </remarks>
	private static void AppendMarkIfItHasABase(StringBuilder builder, string input, int index, int length, bool hasBase)
	{
		if (hasBase)
		{
			builder.Append(input, index, length);
		}
	}

	/// <summary>
	/// Determines whether the lowercase suffix after an in-word apostrophe is uppercased onto the word
	/// before it, as <c>"CEO's"</c> becomes <c>"CEOS"</c>.
	/// </summary>
	/// <param name="input">The string being converted.</param>
	/// <param name="previousLetterStart">The index of the letter before the apostrophe.</param>
	/// <param name="nextStart">The index of the code point after the apostrophe.</param>
	/// <param name="uppercaseSuffix">Whether an earlier suffix of the same word was uppercased.</param>
	/// <param name="lowercaseSuffix">Whether the word is already being lowercased.</param>
	/// <returns><c>true</c> if the suffix is uppercased; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// A capital that is already being lowercased (the <c>"ARTAGNAN"</c> of <c>"d'ARTAGNAN's"</c>) does not
	/// uppercase the suffix after it, or the suffix would split off as a word of its own. Once a word's suffix
	/// is being uppercased, every later lowercase suffix of that word is too, so <c>"I'd've"</c> reads as the
	/// one word <c>"IDVE"</c> rather than <c>"ID"</c> and <c>"ve"</c> (#109). A capital that ends a run of
	/// capitals keeps a one-capital plural suffix uppercase too (the <c>"Ts"</c> of <c>"DON'Ts"</c>), or the
	/// O'Neil rule lowers it and the run splits as <c>"DO"</c> + <c>"Nts"</c>.
	/// <para>
	/// A single capital after a digit or a caseless letter starts a word of its own (<c>"4K"</c> -> <c>"4 K"</c>),
	/// so its suffix is not uppercased onto it either: <c>"4KS"</c> would read as an all-caps run that stays in
	/// the digit's word, while Title case still breaks before the capital (#161).
	/// </para>
	/// </remarks>
	private static bool UppercasesSuffix(string input, int previousLetterStart, int nextStart, bool uppercaseSuffix, bool lowercaseSuffix)
	{
		if (lowercaseSuffix
			|| (char.IsUpper(input, previousLetterStart) && IsSingleCapitalAfterDigitOrCaselessLetter(input, previousLetterStart)))
		{
			return false;
		}

		if (AreLettersFromIndexLowercase(input, nextStart))
		{
			return uppercaseSuffix || char.IsUpper(input, previousLetterStart);
		}

		return char.IsUpper(input, previousLetterStart)
			&& EndsCapitalRun(input, previousLetterStart)
			&& IsCapitalThenLowercase(input, nextStart);
	}

	/// <summary>
	/// Determines whether the capital at <paramref name="index"/> directly follows a digit or a caseless
	/// letter, so that it is a capital run of one after it.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the capital.</param>
	/// <returns><c>true</c> if the code point before the capital, past any combining marks, is a digit or a caseless letter; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// <see cref="IsWordBoundary"/> breaks before such a capital unless a second capital follows it, as
	/// <see cref="IsWholeCapitalRun"/> describes. Uppercasing an apostrophe suffix onto it would supply that
	/// second capital, so only the converters that drop the apostrophe would keep it in the digit's word.
	/// </remarks>
	private static bool IsSingleCapitalAfterDigitOrCaselessLetter(string input, int index)
	{
		if (index <= 0)
		{
			return false;
		}

		int previousStart = SkipBackOverCombiningMarks(input, index >= 2 && char.IsSurrogatePair(input, index - 2) ? index - 2 : index - 1);
		return IsNumberCharacter(input, previousStart) || IsCaselessLetter(input, previousStart);
	}

	/// <summary>
	/// Returns <paramref name="letter"/> lowercased when <paramref name="lowercase"/> is set, then uppercased
	/// when <paramref name="uppercase"/> is set.
	/// </summary>
	/// <param name="letter">The letter, as a string of one or two UTF-16 code units.</param>
	/// <param name="lowercase">Whether to lowercase it.</param>
	/// <param name="uppercase">Whether to uppercase it.</param>
	/// <returns>The letter, case-mapped as asked.</returns>
	private static string CaseLetter(string letter, bool lowercase, bool uppercase)
	{
		letter = LowercaseIf(letter, lowercase);
		return uppercase ? ToUpperInvariantFull(letter) : letter;
	}

	/// <summary>
	/// Determines whether the capital at <paramref name="index"/> follows another capital, so that it ends a
	/// run of two or more, as the <c>"N"</c> of <c>"DON"</c> does.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of a capital letter.</param>
	/// <returns><c>true</c> if the letter before it, past any combining marks, is uppercase; otherwise, <c>false</c>.</returns>
	private static bool EndsCapitalRun(string input, int index)
	{
		if (index == 0)
		{
			return false;
		}

		int previous = SkipBackOverCombiningMarks(input, index - (index >= 2 && char.IsSurrogatePair(input, index - 2) ? 2 : 1));
		return char.IsUpper(input, previous);
	}

	/// <summary>
	/// Determines whether the run of letters starting at <paramref name="start"/> is one capital followed only
	/// by lowercase letters, as the <c>"Ts"</c> of <c>"DON'Ts"</c> is.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="start">The index of the first letter of the run.</param>
	/// <returns><c>true</c> if the run is a capital and then lowercase letters only; otherwise, <c>false</c>.</returns>
	private static bool IsCapitalThenLowercase(string input, int start) =>
		char.IsUpper(input, start)
		&& AreLettersFromIndexLowercase(input, SkipOverCombiningMarks(input, start + CodePointLength(input, start)));

	/// <summary>
	/// Determines whether the letter before an in-word apostrophe is lowercase and every letter in the run
	/// after it is uppercase, as in <c>"o'NEIL"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="previousStart">The index of the letter before the apostrophe.</param>
	/// <param name="nextStart">The index of the letter after the apostrophe.</param>
	/// <returns><c>true</c> if the run after the apostrophe should be lowercased; otherwise, <c>false</c>.</returns>
	private static bool IsCapitalRunAfterLowercaseLetter(string input, int previousStart, int nextStart) =>
		char.IsLower(input, previousStart) && AreLettersFromIndexUppercase(input, nextStart);

	/// <summary>
	/// Returns <paramref name="letter"/> lowercased when <paramref name="lowercase"/> is set, otherwise unchanged.
	/// </summary>
	/// <param name="letter">The letter, as a string of one or two UTF-16 code units.</param>
	/// <param name="lowercase">Whether to lowercase it.</param>
	/// <returns>The letter, lowercased if asked.</returns>
	private static string LowercaseIf(string letter, bool lowercase) => lowercase ? ToLowerInvariantFull(letter) : letter;

	/// <summary>
	/// Determines whether the letter after an in-word apostrophe is a capital that the letters around it
	/// show should be lowercase.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="previousStart">The index of the letter before the apostrophe.</param>
	/// <param name="nextStart">The index of the letter after the apostrophe.</param>
	/// <returns><c>true</c> if the letter after the apostrophe should be lowercased; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// The letter follows the case of the letter after it when there is one, so <c>"O'Neil"</c> lowers the
	/// <c>"N"</c> while <c>"O'NEIL"</c> keeps it. At the end of the word it follows the letter before the
	/// apostrophe instead, so <c>"Don'T"</c> lowers the <c>"T"</c> while <c>"DON'T"</c> keeps it.
	/// </remarks>
	private static bool IsCapitalAfterApostropheInLowercaseContext(string input, int previousStart, int nextStart)
	{
		if (!IsUpperOrTitlecase(input, nextStart))
		{
			return false;
		}

		// A decomposed capital ("E" + U+0301) is looked past to the letter after its accent.
		int afterNextStart = SkipOverCombiningMarks(input, nextStart + CodePointLength(input, nextStart));
		return afterNextStart < input.Length && char.IsLetter(input, afterNextStart)
			? char.IsLower(input, afterNextStart)
			: !char.IsUpper(input, previousStart);
	}

	/// <summary>
	/// Determines whether every letter in the run of letters starting at <paramref name="start"/> is lowercase.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="start">The index of the first letter of the run.</param>
	/// <returns><c>true</c> if no letter in the run is uppercase or titlecase; otherwise, <c>false</c>.</returns>
	/// <remarks>Combining marks are stepped over, so a decomposed accent does not end the run.</remarks>
	private static bool AreLettersFromIndexLowercase(string input, int start)
	{
		for (int i = start; i < input.Length && char.IsLetter(input, i); i = SkipOverCombiningMarks(input, i + CodePointLength(input, i)))
		{
			if (!char.IsLower(input, i))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Determines whether every letter in the run of letters starting at <paramref name="start"/> is uppercase.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="start">The index of the first letter of the run.</param>
	/// <returns><c>true</c> if every letter in the run is uppercase; otherwise, <c>false</c>.</returns>
	/// <remarks>Combining marks are stepped over, so a decomposed accent does not end the run.</remarks>
	private static bool AreLettersFromIndexUppercase(string input, int start)
	{
		for (int i = start; i < input.Length && char.IsLetter(input, i); i = SkipOverCombiningMarks(input, i + CodePointLength(input, i)))
		{
			if (!char.IsUpper(input, i))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="start"/> is an apostrophe with a letter or
	/// digit before it and a letter after it.
	/// </summary>
	/// <param name="input">The string being processed.</param>
	/// <param name="previousStart">The index of the preceding code point, or -1 if there is none.</param>
	/// <param name="start">The index of the code point to test.</param>
	/// <param name="nextStart">The index of the following code point, which may be past the end.</param>
	/// <returns><c>true</c> if the code point is an in-word apostrophe; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// A combining mark before the apostrophe is skipped to reach its base letter, so a decomposed accent
	/// (<c>"e"</c> + U+0301) counts as a letter just as the composed <c>"é"</c> does.
	/// <para>
	/// A digit before the apostrophe counts too, so the plural <c>"1990's"</c> stays one word rather than
	/// splitting off its <c>"s"</c>, the same as <c>"1990s"</c> does.
	/// </para>
	/// </remarks>
	private static bool IsApostropheWithinWord(string input, int previousStart, int start, int nextStart) =>
		input[start] is '\'' or '\u2019'
		&& previousStart >= 0
		&& nextStart < input.Length
		&& IsLetterOrNumberCharacter(input, SkipBackOverCombiningMarks(input, previousStart))
		&& char.IsLetter(input, nextStart);

	/// <summary>
	/// Inserts a space at each case change, such as transitions from lower to upper or from a
	/// letter to a non-letter.
	/// </summary>
	/// <param name="input">The string to process.</param>
	/// <returns>A new string with a space inserted at each word boundary.</returns>
	/// <remarks>
	/// This walks by code point, for the same reason
	/// <see cref="ReplaceNonAlphaNumericWithSpace"/> does. The regex this replaces tested
	/// <c>\p{L}</c> and <c>\p{Lu}</c> per UTF-16 code unit, so a letter outside the Basic
	/// Multilingual Plane read as a non-letter and had a spurious word boundary inserted
	/// before it.
	/// </remarks>
	private static string SplitOnCaseChange(string input) => SplitOnCaseChange(input, breakBeforeAnyNonLetter: true);

	/// <summary>
	/// Inserts a space at each case change, and before whatever follows a letter as
	/// <paramref name="breakBeforeAnyNonLetter"/> selects.
	/// </summary>
	/// <param name="input">The string to process.</param>
	/// <param name="breakBeforeAnyNonLetter">
	/// <c>true</c> to break between a letter and any non-letter that follows it; <c>false</c> to break
	/// only between a letter and a digit, leaving punctuation attached to the word before it.
	/// </param>
	/// <returns>A new string with a space inserted at each word boundary.</returns>
	private static string SplitOnCaseChange(string input, bool breakBeforeAnyNonLetter)
	{
		StringBuilder builder = new(input.Length);
		int previousStart = -1;

		for (int i = 0; i < input.Length;)
		{
			int length = CodePointLength(input, i);
			int nextStart = i + length;

			if (previousStart >= 0 && IsWordBoundary(input, previousStart, i, nextStart, breakBeforeAnyNonLetter))
			{
				builder.Append(' ');
			}

			builder.Append(input, i, length);
			previousStart = i;
			i = nextStart;
		}

		return builder.ToString();
	}

	/// <summary>
	/// Determines whether a word boundary falls immediately before the code point at
	/// <paramref name="start"/>.
	/// </summary>
	/// <param name="input">The string being split.</param>
	/// <param name="previousStart">The index of the preceding code point.</param>
	/// <param name="start">The index of the code point to test.</param>
	/// <param name="nextStart">The index of the following code point, which may be past the end.</param>
	/// <param name="breakBeforeAnyNonLetter">
	/// <c>true</c> to break between a letter and any non-letter; <c>false</c> to break only between a letter and a digit.
	/// </param>
	/// <returns><c>true</c> if a space belongs before <paramref name="start"/>; otherwise, <c>false</c>.</returns>
	private static bool IsWordBoundary(string input, int previousStart, int start, int nextStart, bool breakBeforeAnyNonLetter)
	{
		// A combining mark belongs to the letter before it, so no boundary falls before one, and a code
		// point after it is judged against that letter rather than against the mark.
		if (IsCombiningMark(input, start))
		{
			return false;
		}

		previousStart = SkipBackOverCombiningMarks(input, previousStart);

		// A lowercase letter with no uppercase form, such as "ß" or "ﬁ", survives uppercasing, so it
		// takes the case of the nearest letter that has one: "STRAßE" is a single all-caps word, and
		// the "ß" of "GROßBar" is uppercase, so "Bar" starts a word after it. The combining marks of a
		// decomposed capital ("E" + U+0301) are skipped first, so "XMLÉtude" splits the same way
		// whether its "É" is composed or not. The inherited case is looked up only before a capital,
		// where it can matter, so a long run of such letters is not walked back over at each one.
		bool previousIsLetter = char.IsLetter(input, previousStart);
		bool currentIsUpper = IsUpperOrTitlecase(input, start);
		bool previousIsUpper = IsUpperOrTitlecase(input, previousStart) || (currentIsUpper && InheritsUppercase(input, previousStart));

		// The full title case of "ŉ" is "ʼN", whose U+02BC is a modifier letter. Before a capital it
		// opens that word, so "DieʼNBoek" breaks before the "ʼ" and keeps "ʼN" together, instead of
		// treating it as a caseless letter that joins the word before it.
		if (IsWordInitialApostrophe(input, previousStart))
		{
			return false;
		}

		// After a capital, the same "ʼ" is the apostrophe inside an all-caps word, as in the Ukrainian
		// "МʼЯСО", and the converters never write "ʼN" there: macro case turns "DieʼNBoek" into "DIE_ʼN_BOEK".
		if (IsWordInitialApostrophe(input, start))
		{
			return (previousIsLetter && !IsUpperOrTitlecase(input, previousStart)) || IsNumberCharacter(input, previousStart);
		}

		// The checks within a run of capitals scan ahead, so they run only when both letters are capitals:
		// run at every code point, the scan made a long run of letters with no uppercase form quadratic.
		if (previousIsUpper && currentIsUpper && IsWordBoundaryWithinCapitalRun(input, previousStart, start, nextStart))
		{
			return true;
		}

		// The start of a capitalised word: "fooBar" breaks before the "B". Only a letter or digit can
		// end the word before it, so "(Hello" and "don'T" do not split away from their punctuation.
		// After a digit, a run of capitals that ends the word is that word's own letters uppercased,
		// as MACRO_CASE writes "1st" as "1ST", so it stays in the digit's word. A caseless letter (Han,
		// kana, Hangul) is treated the same way: MACRO_CASE writes "用户id" as "用户ID", so that run stays
		// whole too, while "名Abc" still breaks before the "A".
		// currentIsUpper is tested first because EndsWordThatIsNotUppercase scans backward over a run of
		// letters with no uppercase form, which is quadratic when repeated at every code point of one.
		bool previousIsCaseless = IsCaselessLetter(input, previousStart);
		if (currentIsUpper && EndsWordThatIsNotUppercase(input, previousStart)
			&& ((previousIsLetter && !previousIsCaseless) || ((previousIsCaseless || IsNumberCharacter(input, previousStart)) && !IsWholeCapitalRun(input, start))))
		{
			return true;
		}

		// A letter followed by a non-letter: "abc123" breaks before the "1", and, when asked to,
		// "abc_def" breaks before the "_".
		if (!previousIsLetter || char.IsLetter(input, start))
		{
			return false;
		}

		return breakBeforeAnyNonLetter || IsNumberCharacter(input, start);
	}

	/// <summary>
	/// Determines whether a word boundary falls before the capital at <paramref name="start"/>, which
	/// follows another capital.
	/// </summary>
	/// <param name="input">The string being split.</param>
	/// <param name="previousStart">The index of the preceding capital, past any combining marks.</param>
	/// <param name="start">The index of the capital to test.</param>
	/// <param name="nextStart">The index of the following code point, which may be past the end.</param>
	/// <returns><c>true</c> if a space belongs before <paramref name="start"/>; otherwise, <c>false</c>.</returns>
	private static bool IsWordBoundaryWithinCapitalRun(string input, int previousStart, int start, int nextStart)
	{
		// An uppercase letter with no lowercase form, such as "ℝ" or "𝐀", is a word of its own after a
		// capital, as it already is after a lowercase letter ("fooℝ" is "foo ℝ"). Kept in the acronym,
		// it survived the acronym's lowercasing, so "APIℝ" became "apiℝ" and that split again into
		// "api ℝ". A run of such letters ("ℝℂ") stays together.
		if (IsUppercaseWithNoLowercase(input, start))
		{
			return !IsUppercaseWithNoLowercase(input, previousStart);
		}

		// The tail of an acronym run that begins a new word: "XMLDoc" breaks before the "D". A lone
		// plural "s" is not a word, so "APIs" and "getIDs" keep the acronym whole, unless it spells
		// "Is" or "As" before the next word: "UserIDIsValid" breaks before the "I".
		int casedNextStart = SkipLowercaseWithNoUppercase(input, SkipOverCombiningMarks(input, nextStart));
		return casedNextStart < input.Length && char.IsLower(input, casedNextStart)
			&& (!IsPluralSuffix(input, casedNextStart) || IsIsOrAsBeforeNextWord(input, start, casedNextStart));
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a letter without case, such as
	/// Han, kana or Hangul.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is a letter that is neither uppercase, lowercase nor titlecase; otherwise, <c>false</c>.</returns>
	private static bool IsCaselessLetter(string input, int index) =>
		CharUnicodeInfo.GetUnicodeCategory(input, index) is UnicodeCategory.OtherLetter or UnicodeCategory.ModifierLetter;

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a U+02BC MODIFIER LETTER
	/// APOSTROPHE followed by a capital, as in <c>"ʼN"</c>, the full title case of <c>"ŉ"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the apostrophe starts a capitalised word; otherwise, <c>false</c>.</returns>
	private static bool IsWordInitialApostrophe(string input, int index) =>
		input[index] == 'ʼ' && index + 1 < input.Length && char.IsUpper(input, index + 1);

	/// <summary>
	/// Determines whether a word starts at <paramref name="index"/> with a U+02BC followed by a capital.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="previousStart">The index of the preceding code point, or -1 at the start.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if <see cref="IsWordInitialApostrophe"/> holds and no word character precedes it; otherwise, <c>false</c>.</returns>
	private static bool StartsWordWithApostrophe(string input, int previousStart, int index) =>
		IsWordInitialApostrophe(input, index) && (previousStart < 0 || !IsWordCharacter(input, previousStart));

	/// <summary>
	/// Determines whether a word starts at <paramref name="index"/> with a U+02BC followed by a lowercase
	/// letter in the BMP, as in <c>"ʼn"</c>, the recommended spelling of the deprecated <c>"ŉ"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="previousStart">The index of the preceding code point, or -1 at the start.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <param name="nextStart">The index of the code point after it.</param>
	/// <returns><c>true</c> if the apostrophe starts a word and a lowercase letter follows it; otherwise, <c>false</c>.</returns>
	private static bool StartsWordWithApostropheBeforeLowercase(string input, int previousStart, int index, int nextStart) =>
		input[index] == 'ʼ'
		&& nextStart < input.Length
		&& !char.IsSurrogate(input[nextStart])
		&& char.IsLower(input[nextStart])
		&& (previousStart < 0 || !IsWordCharacter(input, previousStart));

	/// <summary>
	/// Determines whether a run of at least two capitals starts at <paramref name="index"/> and ends its
	/// word, at the end of the string or before a non-letter.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first capital of the run.</param>
	/// <returns><c>true</c> if the run is the rest of an all-caps word; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// After a digit, such a run is how <see cref="ToMacroCase(string)"/> writes the letters of a word
	/// such as <c>"1st"</c> or <c>"win32api"</c>, so <c>"1ST"</c> and <c>"WIN_32API"</c> stay whole. A
	/// capital that starts a capitalised word is not a run that ends the word, so <c>"UTF8String"</c>
	/// and <c>"Win32Api"</c> still break after the digit. A single capital is left breaking too: it
	/// cannot be told apart from a one-letter word, as in <c>"X١٢٣Y"</c>.
	/// </remarks>
	private static bool IsWholeCapitalRun(string input, int index)
	{
		int capitals = 0;

		while (index < input.Length && (char.IsLetter(input, index) || IsCombiningMark(input, index)))
		{
			if (char.IsUpper(input, index))
			{
				capitals++;
			}
			else if (!IsCombiningMark(input, index) && !IsLowercaseWithNoUppercase(input, index))
			{
				return false;
			}

			index += CodePointLength(input, index);
		}

		return capitals >= 2;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a lone <c>"s"</c> that ends its
	/// word, as in the plural acronym <c>"APIs"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the lowercase letter after an acronym run.</param>
	/// <returns>
	/// <c>true</c> if the code point is <c>"s"</c> followed by the end of the string, a non-letter or a
	/// capital; otherwise, <c>false</c>.
	/// </returns>
	/// <remarks>
	/// A capital after the <c>"s"</c> starts the next word, so <c>"PDFsAndDOCs"</c> splits into
	/// <c>"PDFs And DOCs"</c>. A longer lowercase run is a real word, so <c>"HTTPServer"</c> still splits
	/// before the <c>"S"</c>.
	/// </remarks>
	private static bool IsPluralSuffix(string input, int index)
	{
		if (input[index] != 's')
		{
			return false;
		}

		// A combining mark makes the "s" a different letter, as the composed "ś" is, so it is not a plural.
		int nextStart = index + 1;
		return nextStart >= input.Length || (!char.IsLetter(input, nextStart) && !IsCombiningMark(input, nextStart)) || char.IsUpper(input, nextStart);
	}

	/// <summary>
	/// Determines whether the capital at <paramref name="capitalStart"/> and the <c>"s"</c> at
	/// <paramref name="suffixStart"/> spell the word <c>"Is"</c> or <c>"As"</c>, followed by the
	/// capital that starts the next word.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="capitalStart">The index of the capital that ends the acronym run.</param>
	/// <param name="suffixStart">The index of the <c>"s"</c> that follows it.</param>
	/// <returns>
	/// <c>true</c> if the capital is <c>"I"</c> or <c>"A"</c>, the <c>"s"</c> directly follows it and a
	/// capital follows the <c>"s"</c>; otherwise, <c>false</c>.
	/// </returns>
	/// <remarks>
	/// <c>"Is"</c> and <c>"As"</c> have the same shape as a plural acronym, so without this
	/// <c>"UserIDIsValid"</c> would read as the plural of <c>"IDI"</c>. An <c>"s"</c> that ends the word,
	/// as in <c>"APIs"</c> or <c>"getIDs"</c>, is still a plural. The cost is that a plural acronym ending
	/// in <c>"I"</c> or <c>"A"</c> and followed by another word, such as <c>"APIsList"</c>, splits as
	/// <c>"AP Is List"</c>.
	/// </remarks>
	private static bool IsIsOrAsBeforeNextWord(string input, int capitalStart, int suffixStart)
	{
		int nextStart = suffixStart + 1;
		return (input[capitalStart] == 'I' || input[capitalStart] == 'A')
			&& suffixStart == capitalStart + 1
			&& nextStart < input.Length
			&& char.IsUpper(input, nextStart);
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a lowercase letter that
	/// uppercasing leaves unchanged, such as <c>"ß"</c>, <c>"ﬁ"</c> or <c>"ŉ"</c>.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is lowercase and has no uppercase form; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// Such a letter is still present, and still lowercase, in the output of
	/// <see cref="ToMacroCase(string)"/>, so it must not count as lowercase when the words of an
	/// all-caps string are found again.
	/// </remarks>
	private static bool IsLowercaseWithNoUppercase(string input, int index)
	{
		if (!char.IsLower(input, index))
		{
			return false;
		}

#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
		string codePoint = input.Substring(index, CodePointLength(input, index));
#pragma warning restore IDE0057
#else
		string codePoint = input[index..(index + CodePointLength(input, index))];
#endif
		return string.Equals(ToUpperInvariantFull(codePoint), codePoint, StringComparison.Ordinal);
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is an uppercase letter with no
	/// lowercase form, such as <c>"ℝ"</c> (U+211D) or <c>"𝐀"</c> (U+1D400).
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is uppercase and has no lowercase form; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// Such a letter is still present, and still uppercase, in the output of
	/// <see cref="ToSnakeCase(string)"/>, so it must not be lowercased along with an acronym it ends.
	/// </remarks>
	private static bool IsUppercaseWithNoLowercase(string input, int index)
	{
		if (!char.IsUpper(input, index))
		{
			return false;
		}

#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
		string codePoint = input.Substring(index, CodePointLength(input, index));
#pragma warning restore IDE0057
#else
		string codePoint = input[index..(index + CodePointLength(input, index))];
#endif
		return string.Equals(ToLowerInvariantFull(codePoint), codePoint, StringComparison.Ordinal);
	}

	/// <summary>
	/// Returns the index of the first code point at or after <paramref name="index"/> that is not a
	/// lowercase letter with no uppercase form.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index to start from, which may be past the end.</param>
	/// <returns>The index found, or the length of <paramref name="input"/> if there is none.</returns>
	private static int SkipLowercaseWithNoUppercase(string input, int index)
	{
		while (index < input.Length && IsLowercaseWithNoUppercase(input, index))
		{
			index += CodePointLength(input, index);
		}

		return index;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a lowercase letter with no
	/// uppercase form that takes the case of an uppercase letter before it in the same word.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the nearest letter before it that has an uppercase form is uppercase; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// The <c>"ß"</c> of <c>"GROß"</c> and the <c>"ﬀ"</c> of <c>"Oﬀ"</c> count as uppercase, so a
	/// capitalised word after them is the tail of an acronym run and starts a new word. With no such
	/// letter before it, as in <c>"ﬁDoc"</c>, it is not uppercase.
	/// </remarks>
	private static bool InheritsUppercase(string input, int index)
	{
		if (!IsLowercaseWithNoUppercase(input, index))
		{
			return false;
		}

		for (int i = index; i > 0;)
		{
			i -= i >= 2 && char.IsSurrogatePair(input, i - 2) ? 2 : 1;

			if (!IsLowercaseWithNoUppercase(input, i))
			{
				return char.IsUpper(input, i);
			}
		}

		return false;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> ends a word that is not uppercase,
	/// so that a capital after it starts a new word.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point before the capital.</param>
	/// <returns><c>true</c> if a capital after the code point starts a new word; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// A lowercase letter with no uppercase form takes the case of the nearest letter before it in the
	/// same word, so <c>"STRAßE"</c> does not break before the <c>"E"</c> while <c>"großFoo"</c> still
	/// breaks before the <c>"F"</c>. With no such letter, as in <c>"ﬁLE"</c>, it does not end a word.
	/// </remarks>
	private static bool EndsWordThatIsNotUppercase(string input, int index)
	{
		if (!IsLowercaseWithNoUppercase(input, index))
		{
			return !IsUpperOrTitlecase(input, index);
		}

		for (int i = index; i > 0;)
		{
			i -= i >= 2 && char.IsSurrogatePair(input, i - 2) ? 2 : 1;

			if (!IsLowercaseWithNoUppercase(input, i))
			{
				return char.IsLetter(input, i) && !IsUpperOrTitlecase(input, i);
			}
		}

		return false;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is a titlecase letter followed directly by a capital.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <param name="category">The Unicode category of the code point.</param>
	/// <returns><c>true</c> if the code point is titlecase and the next letter, past any combining marks, is uppercase; otherwise, <c>false</c>.</returns>
	private static bool IsTitlecaseBeforeCapital(string input, int index, UnicodeCategory category)
	{
		if (category != UnicodeCategory.TitlecaseLetter)
		{
			return false;
		}

		int nextStart = SkipOverCombiningMarks(input, index + CodePointLength(input, index));
		return nextStart < input.Length && char.IsUpper(input, nextStart);
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> is an uppercase or titlecase letter.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is in category Lu or Lt; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// A titlecase digraph (<c>"ǅ"</c>, <c>"ǈ"</c>, <c>"ǋ"</c>, <c>"ǲ"</c>) is the capitalised form that starts
	/// a word, but <see cref="char.IsUpper(string, int)"/> returns <c>false</c> for it. Counting it as a capital
	/// lets <c>"msǅ"</c> break before the digraph, as Pascal case writes it, and keeps <c>"ǅEMAL"</c> whole.
	/// </remarks>
	private static bool IsUpperOrTitlecase(string input, int index) =>
		char.IsUpper(input, index) || CharUnicodeInfo.GetUnicodeCategory(input, index) == UnicodeCategory.TitlecaseLetter;

	/// <summary>
	/// Returns a copy of this string, trimmed and with runs of spaces collapsed to one, with the first character converted to lowercase.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string with the first character converted to lowercase.</returns>
	/// <remarks>
	/// The string is trimmed before the first character is chosen, so leading whitespace does not
	/// take the place of the first letter.
	/// The first character is the first code point, so a letter outside the Basic Multilingual
	/// Plane is case-mapped as a whole rather than through its high surrogate alone, which would
	/// leave it unchanged.
	/// </remarks>
	public static string ToLowercaseFirstChar(this string input)
	{
		Ensure.NotNull(input);
		return MapFirstCodePoint(CollapseSpaces(input).Trim(), ToLowerInvariantFull);
	}

	/// <summary>
	/// Returns a copy of this string, trimmed and with runs of spaces collapsed to one, with the first character converted to uppercase.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string with the first character converted to uppercase.</returns>
	/// <remarks>
	/// The string is trimmed before the first character is chosen, so leading whitespace does not
	/// take the place of the first letter.
	/// The first character is the first code point, for the same reason as in
	/// <see cref="ToLowercaseFirstChar(string)"/>.
	/// </remarks>
	public static string ToUppercaseFirstChar(this string input)
	{
		Ensure.NotNull(input);
		return MapFirstCodePoint(CollapseSpaces(input).Trim(), ToUpperInvariantFull);
	}

	/// <summary>
	/// Applies <paramref name="map"/> to the first code point of <paramref name="input"/>, leaving the rest unchanged.
	/// </summary>
	/// <param name="input">The string to process.</param>
	/// <param name="map">The mapping to apply to the first code point, given as a string of one or two UTF-16 code units.</param>
	/// <returns>A new string with the first code point mapped, or <paramref name="input"/> if it is empty.</returns>
	private static string MapFirstCodePoint(string input, Func<string, string> map)
	{
		if (input.Length == 0)
		{
			return input;
		}

		int length = CodePointLength(input, 0);
#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
		return map(input.Substring(0, length)) + input.Substring(length);
#pragma warning restore IDE0057
#else
		return map(input[..length]) + input[length..];
#endif
	}

	/// <summary>
	/// Lowercases every word whose letters are all uppercase, leaving the rest alone.
	/// </summary>
	/// <param name="input">The string to process.</param>
	/// <returns>A new string with each all-caps word lowercased.</returns>
	/// <remarks>
	/// <see cref="TextInfo.ToTitleCase(string)"/> preserves a word that is all caps, on the assumption
	/// that it is an acronym. Lowering such a word first is what normalizes it instead, and deciding
	/// this per word rather than for the whole string is what keeps a word's result independent of its
	/// neighbours.
	/// <para>
	/// A word here is a maximal run of letters and apostrophes, which is what
	/// <see cref="TextInfo.ToTitleCase(string)"/> treats as a word. Splitting only on spaces would miss
	/// the words it finds either side of a <c>'-'</c>, a <c>'.'</c> or a tab, so <c>"foo-BAR"</c> would
	/// keep <c>"BAR"</c> as an acronym while <c>"FOO-BAR"</c> normalized it.
	/// </para>
	/// </remarks>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Lowercasing is the point: TextInfo.ToTitleCase then capitalizes the first letter of each word.")]
	private static string LowercaseAllCapsWords(string input)
	{
		StringBuilder builder = new(input.Length);
		int i = 0;

		while (i < input.Length)
		{
			if (!IsWordCharacter(input, i))
			{
				builder.Append(input[i]);
				i++;
				continue;
			}

			int wordStart = i;

			while (i < input.Length && IsWordCharacter(input, i))
			{
				i += CodePointLength(input, i);
			}

#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
			string word = input.Substring(wordStart, i - wordStart);
#pragma warning restore IDE0057
#else
			string word = input[wordStart..i];
#endif
			// An "İ" is left for TitleCaseKeepingTypographicApostrophes to map, so one that starts the
			// word keeps its dot: "İZMİR" becomes "İzmir", the same as "İzmir" does.
			if (!IsAllCaps(StemBeforeApostrophe(word)))
			{
				builder.Append(word);
			}
			else if (IsWordInitialApostrophe(word, 0))
			{
				// "ʼN" is the title case of "ŉ", not an acronym, so its capital is kept.
				string lowered = ToLowerInvariantWithFinalSigma(word);
				builder.Append(word, 0, 2).Append(lowered, 2, lowered.Length - 2);
			}
			else
			{
				builder.Append(ToLowerInvariantWithFinalSigma(word));
			}
		}

		return builder.ToString();
	}

	/// <summary>
	/// Returns the part of <paramref name="word"/> before its first in-word apostrophe, or the whole
	/// word if it has none.
	/// </summary>
	/// <param name="word">A word as <see cref="LowercaseAllCapsWords"/> finds it.</param>
	/// <returns>The letters that decide whether <paramref name="word"/> is all caps.</returns>
	/// <remarks>
	/// A possessive or contraction suffix is conventionally lowercase even on an acronym, so
	/// <c>"CEO's"</c> is all caps in the sense that matters. Judging it by its stem normalizes it the
	/// same way as <c>"CEO"</c> rather than preserving it as an acronym.
	/// </remarks>
	private static string StemBeforeApostrophe(string word)
	{
		int previousStart = -1;

		for (int i = 0; i < word.Length;)
		{
			int nextStart = i + CodePointLength(word, i);

			if (IsApostropheWithinWord(word, previousStart, i, nextStart))
			{
#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
				return word.Substring(0, i);
#pragma warning restore IDE0057
#else
				return word[..i];
#endif
			}

			previousStart = i;
			i = nextStart;
		}

		return word;
	}

	/// <summary>
	/// Determines whether the code point at <paramref name="index"/> belongs to a word, as
	/// <see cref="LowercaseAllCapsWords"/> defines one: a letter, a combining mark or an apostrophe.
	/// </summary>
	/// <param name="input">The string to inspect.</param>
	/// <param name="index">The index of the first code unit of the code point.</param>
	/// <returns><c>true</c> if the code point is part of a word; otherwise, <c>false</c>.</returns>
	private static bool IsWordCharacter(string input, int index) =>
		char.IsLetter(input, index) || IsCombiningMark(input, index) || input[index] is '\'' or '\u2019';

	/// <summary>
	/// Returns a copy of this string converted to Title Case. Example: "the quick brown fox" becomes "The Quick Brown Fox".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in Title Case.</returns>
	/// <remarks>
	/// An all-caps word is normalized rather than preserved as an acronym, so <c>"HTTP"</c> becomes
	/// <c>"Http"</c> and <c>"parse HTTP header"</c> becomes <c>"Parse Http Header"</c>. The decision is
	/// made per word, so a word converts the same way whatever else is in the string.
	/// <para>
	/// Punctuation stays attached to the word it follows, so <c>"hello, world"</c> becomes
	/// <c>"Hello, World"</c> and <c>"don't stop"</c> becomes <c>"Don't Stop"</c>. An underscore
	/// separates words, so <c>"foo_bar"</c> becomes <c>"Foo Bar"</c>.
	/// </para>
	/// <para>
	/// Georgian has no title case, so a lowercase Georgian letter stays lowercase at the start of a word:
	/// <c>"თბილისი"</c> is left as it is. <see cref="ToPascalCase(string)"/> and
	/// <see cref="ToCamelCase(string)"/> still write a capital there, since it is the only mark of the
	/// word boundary.
	/// </para>
	/// </remarks>
	public static string ToTitleCase(this string input) => ToTitleCase(input, keepGeorgianLowercase: true);

	/// <summary>
	/// Converts <paramref name="input"/> to Title Case, optionally leaving word-initial Georgian letters lowercase.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <param name="keepGeorgianLowercase">
	/// <c>true</c> to follow Unicode's title case for Georgian, which is the lowercase letter itself;
	/// <c>false</c> to keep the Mtavruli capital <see cref="TextInfo.ToTitleCase(string)"/> writes, which
	/// <see cref="ToPascalCase(string)"/> needs to mark the word boundary.
	/// </param>
	/// <returns>A new string in Title Case.</returns>
	private static string ToTitleCase(string input, bool keepGeorgianLowercase)
	{
		Ensure.NotNull(input);

		string output = input.Replace('_', ' ');
		output = SplitOnCaseChange(output, breakBeforeAnyNonLetter: false);
		output = CollapseSpaces(output).Trim();

		// TextInfo.ToTitleCase preserves words that are all caps assuming they are acronyms, so lowercase
		// them first. This is done per word rather than only when the whole string is all caps, because
		// otherwise the same word converts two different ways depending on its neighbours.
		output = LowercaseAllCapsWords(output);
		string titled = TitleCaseKeepingTypographicApostrophes(output);
		output = keepGeorgianLowercase ? RestoreGeorgianLowercase(output, titled) : titled;
		output = TitleCaseWordStartsWithNoSimpleTitlecase(output);

		return LowercaseLettersAfterDigits(output);
	}

	/// <summary>
	/// Undoes each Mtavruli capital that <see cref="TextInfo.ToTitleCase(string)"/> wrote in place of a
	/// lowercase Mkhedruli letter.
	/// </summary>
	/// <param name="before">The string passed to <see cref="TitleCaseKeepingTypographicApostrophes"/>.</param>
	/// <param name="titled">What it returned, which has the same length.</param>
	/// <returns><paramref name="titled"/> with those letters lowercase again.</returns>
	/// <remarks>
	/// Since Unicode 11 the Mkhedruli letters U+10D0 to U+10FA and U+10FD to U+10FF have an uppercase
	/// mapping to Mtavruli (U+1C90 to U+1CBA and U+1CBD to U+1CBF), but their title case is the letter
	/// itself: Georgian is not written with a capital at the start of a word. <see cref="TextInfo.ToTitleCase(string)"/>
	/// uses the uppercase mapping. A letter that was already Mtavruli in the input is left as it is.
	/// </remarks>
	private static string RestoreGeorgianLowercase(string before, string titled)
	{
		char[]? output = null;

		for (int i = 0; i < titled.Length; i++)
		{
			char original = before[i];
			if (original is (>= '\u10D0' and <= '\u10FA') or (>= '\u10FD' and <= '\u10FF')
				&& titled[i] == (char)(original - 0x10D0 + 0x1C90))
			{
				output ??= titled.ToCharArray();
				output[i] = original;
			}
		}

		return output is null ? titled : new string(output);
	}

	/// <summary>
	/// Replaces each word-initial letter that has no single-character title case with its full
	/// Unicode title case, such as <c>"ﬁ"</c> with <c>"Fi"</c>.
	/// </summary>
	/// <param name="input">The output of <see cref="TitleCaseKeepingTypographicApostrophes"/>.</param>
	/// <returns>A new string with those word-initial letters title-cased.</returns>
	/// <remarks>
	/// <see cref="TextInfo.ToTitleCase(string)"/> uses the simple case mapping, which leaves the Latin
	/// ligatures U+FB00 to U+FB06, the Armenian ligatures <c>"և"</c> (U+0587) and U+FB13 to U+FB17, and
	/// <c>"ŉ"</c> (U+0149) lowercase. A word starting with one stayed lowercase, so PascalCase and
	/// camelCase lost the word boundary before it: <c>"the ﬁrst"</c> and <c>"theﬁrst"</c> both became
	/// <c>"Theﬁrst"</c>. The full mappings from SpecialCasing.txt are applied here instead. A ligature
	/// that does not start a word is left as it is; the input is stepped by code point, so a letter
	/// outside the BMP still counts as the word character before it.
	/// </remarks>
	private static string TitleCaseWordStartsWithNoSimpleTitlecase(string input)
	{
		StringBuilder? builder = null;
		int previousStart = -1;

		for (int i = 0; i < input.Length;)
		{
			int length = CodePointLength(input, i);
			string? titlecase = length == 1 ? FullTitlecaseWithNoSimpleTitlecase(input[i]) : null;
			bool startsWord = previousStart < 0 || !(IsWordCharacter(input, previousStart) || IsNumberCharacter(input, previousStart));

			if (titlecase is not null && startsWord)
			{
				builder ??= new StringBuilder(input, 0, i, input.Length + 2);
				builder.Append(titlecase);
			}
			else
			{
				builder?.Append(input, i, length);
			}

			previousStart = i;
			i += length;
		}

		return builder?.ToString() ?? input;
	}

	/// <summary>
	/// Returns the full title case of a letter whose simple title case is the letter itself, or
	/// <c>null</c> for any other character.
	/// </summary>
	/// <param name="letter">The character to map.</param>
	/// <returns>The title case from SpecialCasing.txt, or <c>null</c>.</returns>
	private static string? FullTitlecaseWithNoSimpleTitlecase(char letter) => letter switch
	{
		'\u0149' => "\u02BCN",
		'\uFB00' => "Ff",
		'\uFB01' => "Fi",
		'\uFB02' => "Fl",
		'\uFB03' => "Ffi",
		'\uFB04' => "Ffl",
		'\uFB05' or '\uFB06' => "St",
		'\u0587' => "\u0535\u0582",
		'\uFB13' => "\u0544\u0576",
		'\uFB14' => "\u0544\u0565",
		'\uFB15' => "\u0544\u056B",
		'\uFB16' => "\u054E\u0576",
		'\uFB17' => "\u0544\u056D",
		_ => null,
	};

	/// <summary>
	/// Lowercases each letter that directly follows a digit, or a digit and an apostrophe.
	/// </summary>
	/// <param name="input">The output of <see cref="TitleCaseKeepingTypographicApostrophes"/>.</param>
	/// <returns>A new string with each letter after a digit lowercased.</returns>
	/// <remarks>
	/// <see cref="TextInfo.ToTitleCase(string)"/> treats a letter after a digit as the start of a word,
	/// so <c>"1st place"</c> would become <c>"1St Place"</c>. <see cref="SplitOnCaseChange(string)"/> does
	/// not break between a digit and a letter, so snake_case, kebab-case and MACRO_CASE keep <c>"1st"</c>
	/// as one word. Lowering the letter here makes Title Case, PascalCase and camelCase agree with them,
	/// so <c>x.ToPascalCase().ToSnakeCase()</c> is the same as <c>x.ToSnakeCase()</c>.
	/// <para>
	/// It also treats the letter after an apostrophe as the start of a word, so <c>"the 1990's"</c> would
	/// become <c>"The 1990'S"</c>. A letter after a digit and an in-word apostrophe is lowered for the same
	/// reason, which keeps the suffix as lowercase as <c>"1990s"</c> keeps it.
	/// </para>
	/// </remarks>
	private static string LowercaseLettersAfterDigits(string input)
	{
		StringBuilder builder = new(input.Length);
		int previousStart = -1;
		int beforePreviousStart = -1;

		for (int i = 0; i < input.Length;)
		{
			int length = CodePointLength(input, i);
#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
			string codePoint = input.Substring(i, length);
#pragma warning restore IDE0057
#else
			string codePoint = input[i..(i + length)];
#endif
			bool followsDigit = previousStart >= 0
				&& (IsNumberCharacter(input, previousStart)
					|| (input[previousStart] is '\'' or '\u2019' && beforePreviousStart >= 0 && IsNumberCharacter(input, beforePreviousStart)));
			builder.Append(followsDigit && char.IsLetter(input, i) ? ToLowerInvariantFull(codePoint) : codePoint);
			beforePreviousStart = previousStart;
			previousStart = i;
			i += length;
		}

		return builder.ToString();
	}

	/// <summary>
	/// Applies <see cref="TextInfo.ToTitleCase(string)"/>, treating an in-word U+2019 or format character the
	/// same as an ASCII apostrophe, and case-mapping <c>"İ"</c> and <c>"ı"</c>.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in Title Case.</returns>
	/// <remarks>
	/// <see cref="TextInfo.ToTitleCase(string)"/> keeps the letter after an ASCII <c>'</c> lowercase, but
	/// treats U+2019 as a word separator, so <c>"don’t"</c> would become <c>"Don’T"</c>. Each in-word
	/// U+2019 is swapped for <c>'</c> before the call and restored at the same index afterwards, which is
	/// safe because <see cref="TextInfo.ToTitleCase(string)"/> does not change the string's length. A format
	/// character inside a word, such as a soft hyphen, is swapped the same way, since it too is read as a
	/// separator: <c>"co\u00ADoperate"</c> would become <c>"Co\u00ADOperate"</c>.
	/// <para>
	/// The invariant <see cref="TextInfo"/> leaves <c>"İ"</c> (U+0130) and <c>"ı"</c> (U+0131) unmapped, so
	/// a word could start with <c>"ı"</c> or keep an <c>"İ"</c> mid-word. Each is swapped for <c>"I"</c> or
	/// <c>"i"</c> before the call. Afterwards, an <c>"I"</c> at that index means the letter starts a word, so
	/// <c>"İ"</c> is restored (it is already its own title case) and <c>"ı"</c> becomes <c>"I"</c>; an
	/// <c>"i"</c> means it does not, so <c>"İ"</c> becomes <c>"i"</c> and <c>"ı"</c> is restored.
	/// </para>
	/// <para>
	/// <see cref="TextInfo.ToTitleCase(string)"/> takes the U+02BC of <c>"ʼN"</c>, the full title case of
	/// <c>"ŉ"</c>, for the word's first letter and lowercases the <c>"N"</c>. The capital after a
	/// word-initial U+02BC is restored afterwards, so title-casing <c>"ʼN"</c> again leaves it unchanged.
	/// </para>
	/// <para>
	/// <c>"ŉ"</c> is deprecated, and its recommended spelling is U+02BC followed by <c>"n"</c>.
	/// <see cref="TextInfo.ToTitleCase(string)"/> leaves that <c>"n"</c> lowercase too, so PascalCase and
	/// camelCase had no capital at the word start and joined <c>"ʼn"</c> to the word before it. A lowercase
	/// letter after a word-initial U+02BC is title-cased afterwards, so both spellings become <c>"ʼN"</c>.
	/// </para>
	/// </remarks>
	private static string TitleCaseKeepingTypographicApostrophes(string input)
	{
		char[] characters = input.ToCharArray();
		List<int> substitutions = [];
		List<int> capitalisations = [];
		int previousStart = -1;

		for (int i = 0; i < input.Length;)
		{
			int nextStart = i + CodePointLength(input, i);

			if ((input[i] == '’' && IsApostropheWithinWord(input, previousStart, i, nextStart)) || IsFormatCharacterWithinWord(input, i))
			{
				characters[i] = '\'';
				substitutions.Add(i);
			}
			else if (input[i] is '\u0130' or '\u0131')
			{
				characters[i] = input[i] == '\u0130' ? 'I' : 'i';
				substitutions.Add(i);
			}
			else if (StartsWordWithApostrophe(input, previousStart, i))
			{
				substitutions.Add(nextStart);
			}
			else if (StartsWordWithApostropheBeforeLowercase(input, previousStart, i, nextStart))
			{
				capitalisations.Add(nextStart);
			}

			previousStart = i;
			i = nextStart;
		}

		if (substitutions.Count == 0 && capitalisations.Count == 0)
		{
			return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(input);
		}

		char[] output = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(new string(characters)).ToCharArray();
		RestoreSubstitutions(input, output, substitutions);
		CapitaliseAfterApostrophes(input, output, capitalisations);

		return new string(output);
	}

	/// <summary>
	/// Puts back each character <see cref="TitleCaseKeepingTypographicApostrophes"/> swapped before calling
	/// <see cref="TextInfo.ToTitleCase(string)"/>, case-mapping <c>"İ"</c> and <c>"ı"</c> by whether they start a word.
	/// </summary>
	/// <param name="input">The string before the swaps.</param>
	/// <param name="output">The title-cased characters, changed in place.</param>
	/// <param name="substitutions">The indices that were swapped.</param>
	private static void RestoreSubstitutions(string input, char[] output, List<int> substitutions)
	{
		foreach (int index in substitutions)
		{
			output[index] = (input[index], output[index]) switch
			{
				('\u0130', 'i') => 'i',
				('\u0131', 'I') => 'I',
				_ => input[index],
			};
		}
	}

	/// <summary>
	/// Title-cases each lowercase letter that follows a word-initial U+02BC, as in <c>"ʼn"</c>.
	/// </summary>
	/// <param name="input">The string before title-casing.</param>
	/// <param name="output">The title-cased characters, changed in place.</param>
	/// <param name="capitalisations">The indices of those letters.</param>
	private static void CapitaliseAfterApostrophes(string input, char[] output, List<int> capitalisations)
	{
		foreach (int index in capitalisations)
		{
			output[index] = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(input[index].ToString())[0];
		}
	}

	/// <summary>
	/// Determines whether all alphabetic characters in the specified string are uppercase.
	/// </summary>
	/// <param name="output">The string to check.</param>
	/// <returns>
	/// <c>true</c> if no letter in the string is lowercase or titlecase; otherwise, <c>false</c>.
	/// Letters without case, such as Han, kana or Hangul, are ignored, so a string made only of them is vacuously all caps.
	/// A titlecase digraph followed directly by a capital, as in <c>"ǅEMAL"</c>, is that word written in capitals, so it
	/// does not stop the string being all caps; on its own or before a lowercase letter, as in <c>"ǅemal"</c>, it does.
	/// </returns>
	public static bool IsAllCaps(this string output)
	{
		Ensure.NotNull(output);

		for (int i = 0; i < output.Length;)
		{
			int length = CodePointLength(output, i);

			// Only a letter that has case can stop a string being all caps. A caseless letter, such as
			// the Han, kana or Hangul in "API名", has no lowercase form to be in, so it is skipped like a
			// digit. A lowercase letter with no uppercase form, such as "ß", is left as it is by
			// uppercasing, so it does not stop "STRAßE" from being all caps either.
			UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(output, i);
			if ((category == UnicodeCategory.LowercaseLetter || category == UnicodeCategory.TitlecaseLetter)
				&& !IsLowercaseWithNoUppercase(output, i)
				&& !IsTitlecaseBeforeCapital(output, i, category))
			{
				return false;
			}

			i += length;
		}

		// A string with no letters at all is vacuously all caps.
		return true;
	}

	/// <summary>
	/// Collapses multiple spaces into a single space within the specified string.
	/// </summary>
	/// <param name="output">The string to process.</param>
	/// <returns>A new string with collapsed spaces.</returns>
	private static string CollapseSpaces(string output)
	{
#if NETSTANDARD2_0
		while (output.Contains("  "))
		{
			output = output.Replace("  ", " ");
		}
#else
		while (output.Contains("  ", StringComparison.Ordinal))
		{
			output = output.Replace("  ", " ", StringComparison.Ordinal);
		}
#endif

		return output;
	}

	/// <summary>
	/// Returns a copy of this string converted to PascalCase. Example: "the quick brown fox" becomes "TheQuickBrownFox".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in PascalCase.</returns>
	/// <remarks>
	/// An all-caps word is normalized rather than preserved as an acronym, so <c>"MAX_SIZE"</c> and
	/// <c>"set MAX_SIZE"</c> become <c>"MaxSize"</c> and <c>"SetMaxSize"</c>. The decision is made per
	/// word by <see cref="ToTitleCase(string)"/>, so a word converts the same way whatever else is in
	/// the string.
	/// <para>
	/// A one-letter word that follows another one-letter word is lowercased, so <c>"vector x y"</c>
	/// becomes <c>"VectorXy"</c> rather than <c>"VectorXY"</c>, which would read back as the all-caps
	/// word <c>"XY"</c>. The output then converts back to itself, but the boundary between adjacent
	/// one-letter words is lost by design: <c>"vector_x_y".ToPascalCase().ToSnakeCase()</c> is
	/// <c>"vector_xy"</c>.
	/// </para>
	/// <para>
	/// For the same reason, a two-letter word ending in <c>"s"</c> that follows a one-letter word is
	/// lowercased, so <c>"wait n ms"</c> becomes <c>"WaitNms"</c> rather than <c>"WaitNMs"</c>, which
	/// would read back as the plural acronym <c>"NMs"</c>. That boundary is lost too:
	/// <c>"wait_n_ms".ToPascalCase().ToSnakeCase()</c> is <c>"wait_nms"</c>.
	/// </para>
	/// </remarks>
	public static string ToPascalCase(this string input)
	{
		Ensure.NotNull(input);

		string output = input;
		output = ReplaceNonAlphaNumericWithSpace(output);
		output = SplitOnCaseChange(output);
		output = ToTitleCase(output, keepGeorgianLowercase: false);
		output = LowercaseOneLetterWordsAfterOneLetterWords(output);
#if NETSTANDARD2_0
		output = output.Replace(" ", string.Empty);
#else
		output = output.Replace(" ", string.Empty, StringComparison.Ordinal);
#endif

		return output;
	}

	/// <summary>
	/// Lowercases each one-letter word that directly follows another one-letter word, and each
	/// two-letter word ending in <c>"s"</c>, or word whose only cased letter is its leading capital,
	/// that directly follows a capital one-letter word.
	/// </summary>
	/// <param name="input">The space-separated output of <see cref="ToTitleCase(string)"/>.</param>
	/// <returns>A new string with those words lowercased.</returns>
	/// <remarks>
	/// Joined without spaces, a run of capitalized one-letter words such as <c>"Vector X Y"</c> would
	/// become <c>"VectorXY"</c>, which reads back as the all-caps word <c>"XY"</c> and is normalized to
	/// <c>"VectorXy"</c> on the next conversion. Lowering the later letters here gives
	/// <c>"VectorXy"</c> on the first pass, so PascalCase and camelCase output converts back to itself.
	/// <para>
	/// A capital one-letter word followed by a word such as <c>"Ms"</c> or <c>"Is"</c> has the same
	/// problem: <c>"Wait N Ms"</c> would become <c>"WaitNMs"</c>, which reads back as the plural acronym
	/// <c>"NMs"</c> and is normalized to <c>"WaitNms"</c>. Lowering the two-letter word gives
	/// <c>"WaitNms"</c> on the first pass. <c>"Is"</c> and <c>"As"</c> followed by a capitalised word are
	/// left alone, because <c>"IfXIsNull"</c> reads back as <c>"If X Is Null"</c>.
	/// </para>
	/// </remarks>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "Lowercasing is the point: the letter continues the previous one-letter word.")]
	private static string LowercaseOneLetterWordsAfterOneLetterWords(string input)
	{
		string[] words = input.Split(' ');
		bool previousIsOneLetter = false;

		for (int i = 0; i < words.Length; i++)
		{
			bool isOneLetter = IsOneLetterWord(words[i]);

			// Only a one-letter word still capitalized at this point can join the next word's capital
			// into an acronym run; one lowered above is followed by a capital that starts a new word.
			bool previousIsCapitalOneLetter = previousIsOneLetter && char.IsUpper(words[i - 1], 0);

			// "Is" or "As" before a capitalised word is read back as its own word ("XIsNull" -> "X Is Null"),
			// so only one at the end, or before a digit, has to be lowered.
			bool isIsOrAsBeforeNextWord = (words[i] == "Is" || words[i] == "As")
				&& i + 1 < words.Length && words[i + 1].Length > 0 && char.IsUpper(words[i + 1], 0);

			if ((isOneLetter && previousIsOneLetter)
				|| (previousIsCapitalOneLetter && IsLetterThenPluralS(words[i]) && !isIsOrAsBeforeNextWord)
				|| (previousIsCapitalOneLetter && IsCapitalThenUncased(words[i])))
			{
				words[i] = ToLowerInvariantFull(words[i]);
			}

			previousIsOneLetter = isOneLetter;
		}

		return string.Join(" ", words);
	}

	/// <summary>
	/// Determines whether <paramref name="word"/> starts with a capital letter and has no other cased
	/// letter, as in <c>"Y名"</c>: its only cased letter is the first.
	/// </summary>
	/// <param name="word">The word to inspect.</param>
	/// <returns><c>true</c> if the word's only cased letter is a leading capital; otherwise, <c>false</c>.</returns>
	/// <remarks>
	/// After a capital one-letter word such a word joins into a run of capitals, because caseless
	/// letters are ignored when deciding whether a word is all caps: <c>"X Y名"</c> would become
	/// <c>"XY名"</c>, which reads back as one all-caps word and is normalized to <c>"Xy名"</c>.
	/// </remarks>
	private static bool IsCapitalThenUncased(string word)
	{
		if (word.Length == 0 || !char.IsUpper(word, 0))
		{
			return false;
		}

		for (int i = CodePointLength(word, 0); i < word.Length; i++)
		{
			if (IsCasedLetter(word[i]))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Determines whether <paramref name="word"/> is a single letter, optionally followed by combining
	/// marks, and then a lowercase <c>"s"</c>, as in <c>"Ms"</c> or <c>"Is"</c>.
	/// </summary>
	/// <param name="word">The word to inspect.</param>
	/// <returns><c>true</c> if the word is a letter followed by <c>"s"</c>; otherwise, <c>false</c>.</returns>
	private static bool IsLetterThenPluralS(string word)
	{
		if (word.Length == 0 || !char.IsLetter(word, 0))
		{
			return false;
		}

		int i = SkipOverCombiningMarks(word, CodePointLength(word, 0));
		return i == word.Length - 1 && word[i] == 's';
	}

	/// <summary>
	/// Determines whether <paramref name="word"/> is a single letter, optionally followed by combining marks.
	/// </summary>
	/// <param name="word">The word to inspect.</param>
	/// <returns><c>true</c> if the word is one letter; otherwise, <c>false</c>.</returns>
	private static bool IsOneLetterWord(string word)
	{
		if (word.Length == 0 || !char.IsLetter(word, 0))
		{
			return false;
		}

		for (int i = CodePointLength(word, 0); i < word.Length; i += CodePointLength(word, i))
		{
			if (!IsCombiningMark(word, i))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// Returns a copy of this string converted to camelCase. Example: "the quick brown fox" becomes "theQuickBrownFox".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in camelCase.</returns>
	/// <remarks>
	/// An all-caps word is normalized rather than preserved as an acronym, so <c>"URL"</c> and
	/// <c>"my URL handler"</c> become <c>"url"</c> and <c>"myUrlHandler"</c>. The decision is made per
	/// word by <see cref="ToTitleCase(string)"/>, so a word converts the same way whatever else is in
	/// the string. Adjacent one-letter words fold together as described for
	/// <see cref="ToPascalCase(string)"/>, so <c>"vector x y"</c> becomes <c>"vectorXy"</c>.
	/// <para>
	/// A first letter that is already lowercase is kept as it is rather than uppercased by
	/// <see cref="ToPascalCase(string)"/> and lowered again, which would turn the micro sign <c>"µ"</c>
	/// into the Greek <c>"μ"</c>.
	/// </para>
	/// </remarks>
	public static string ToCamelCase(this string input)
	{
		Ensure.NotNull(input);

		string output = input.ToPascalCase();
		return KeepLowercaseFirstLetter(input, output) ?? output.ToLowercaseFirstChar();
	}

	/// <summary>
	/// Returns <paramref name="pascal"/> with its first code point replaced by the first letter of
	/// <paramref name="input"/>, when that letter is lowercase and is what the first code point was
	/// uppercased from.
	/// </summary>
	/// <param name="input">The string being converted.</param>
	/// <param name="pascal">The PascalCase form of <paramref name="input"/>.</param>
	/// <returns>The camelCase string, or <c>null</c> if the first letter of <paramref name="input"/> is not kept.</returns>
	private static string? KeepLowercaseFirstLetter(string input, string pascal)
	{
		int first = 0;

		while (first < input.Length && !IsLetterOrNumberCharacter(input, first))
		{
			first += CodePointLength(input, first);
		}

		if (first >= input.Length || pascal.Length == 0 || !char.IsLower(input, first))
		{
			return null;
		}

		int length = CodePointLength(input, first);
		int pascalLength = CodePointLength(pascal, 0);
#if NETSTANDARD2_0
#pragma warning disable IDE0057 // Substring cannot be simplified in netstandard2.0
		string letter = input.Substring(first, length);
		string mapped = pascal.Substring(0, pascalLength);
		string rest = pascal.Substring(pascalLength);
#pragma warning restore IDE0057
#else
		string letter = input[first..(first + length)];
		string mapped = pascal[..pascalLength];
		string rest = pascal[pascalLength..];
#endif
		return string.Equals(ToUpperInvariantFull(letter), mapped, StringComparison.Ordinal) ? letter + rest : null;
	}

	/// <summary>
	/// Returns a copy of this string converted to snake_case. Example: "the quick brown fox" becomes "the_quick_brown_fox".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in snake_case.</returns>
	/// <remarks>
	/// The words are lowercased directly rather than uppercased by <see cref="ToMacroCase(string)"/> and
	/// lowered again. That round trip is not an identity for every lowercase letter: <c>"ς"</c> would come
	/// back as <c>"σ"</c> and the micro sign <c>"µ"</c> as the Greek <c>"μ"</c>, so <c>"λόγος"</c> would
	/// change spelling.
	/// </remarks>
	public static string ToSnakeCase(this string input)
	{
		Ensure.NotNull(input);
		return JoinWordsWithUnderscores(input, ToLowerInvariantFull);
	}

	/// <summary>
	/// Returns a copy of this string converted to kebab-case. Example: "the quick brown fox" becomes "the-quick-brown-fox".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in kebab-case.</returns>
	public static string ToKebabCase(this string input)
	{
		Ensure.NotNull(input);

		string output = input.ToSnakeCase();
#if NETSTANDARD2_0
		output = output.Replace("_", "-");
#else
		output = output.Replace("_", "-", StringComparison.Ordinal);
#endif

		return output;
	}

	/// <summary>
	/// Returns a copy of this string converted to MACRO_CASE. Example: "the quick brown fox" becomes "THE_QUICK_BROWN_FOX".
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <returns>A new string in MACRO_CASE.</returns>
	/// <remarks>
	/// <para>
	/// MACRO_CASE output is not always stable when it is converted again. A single capital straight after a
	/// digit starts a new word, as in <c>"4K price"</c> becoming <c>"4_K_PRICE"</c>, but MACRO_CASE writes the
	/// one letter after a digit as a capital too. So <c>"vector2d"</c> becomes <c>"VECTOR_2D"</c>, and
	/// converting that again splits the <c>"D"</c> off: <c>"VECTOR_2_D"</c>, or <c>"vector_2_d"</c> in
	/// snake_case. <c>"texture_2d"</c> and <c>"3d model"</c> behave the same way, as does PascalCase input
	/// such as <c>"Texture2D"</c>.
	/// </para>
	/// <para>
	/// Two or more letters after a digit stay in the digit's word, so <c>"2fa code"</c> and <c>"win32api"</c>
	/// round-trip. Convert from the original text rather than from MACRO_CASE output when a single letter
	/// follows a digit.
	/// </para>
	/// </remarks>
	public static string ToMacroCase(this string input)
	{
		Ensure.NotNull(input);
		return JoinWordsWithUnderscores(input, ToUpperInvariantFull);
	}

	/// <summary>
	/// Splits <paramref name="input"/> into words, case-maps them with <paramref name="caseMap"/>, and joins
	/// them with single underscores.
	/// </summary>
	/// <param name="input">The string to convert.</param>
	/// <param name="caseMap">The case mapping to apply to the split words.</param>
	/// <returns>The case-mapped words joined with underscores.</returns>
	/// <remarks>
	/// MACRO_CASE and snake_case share this, so they always find the same words.
	/// </remarks>
	private static string JoinWordsWithUnderscores(string input, Func<string, string> caseMap)
	{
		string output = input.Trim();
		output = ReplaceNonAlphaNumericWithSpace(output);
		output = caseMap(SplitOnCaseChange(output));
		output = CollapseSpaces(output).Trim();
#if NETSTANDARD2_0
		output = output.Replace(" ", "_");

		while (output.Contains("__"))
		{
			output = output.Replace("__", "_");
		}
#else
		output = output.Replace(" ", "_", StringComparison.Ordinal);

		while (output.Contains("__", StringComparison.Ordinal))
		{
			output = output.Replace("__", "_", StringComparison.Ordinal);
		}
#endif

		return output;
	}
}
