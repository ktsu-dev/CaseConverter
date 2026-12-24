// Copyright (c) 2023-2026 ktsu-dev contributors

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace ktsu.CaseConverter.Test;

[TestClass]
public class CaseConverterTests
{
	[TestMethod]
	public void IsAllCapsShouldReturnTrueWhenStringIsAllCaps()
	{
		string input = "HELLO WORLD";
		bool result = input.IsAllCaps();
		Assert.IsTrue(result, "All uppercase string should be detected as all caps.");
	}

	[TestMethod]
	public void IsAllCapsShouldReturnFalseWhenStringContainsLowercase()
	{
		string input = "Hello WORLD";
		bool result = input.IsAllCaps();
		Assert.IsFalse(result, "String containing lowercase characters should not be detected as all caps.");
	}

	[TestMethod]
	public void IsAllCapsShouldReturnTrueWhenStringHasNoAlphabeticChars()
	{
		string input = "1234!?";
		bool result = input.IsAllCaps();
		Assert.IsTrue(result, "No alpha characters should be considered 'all caps'.");
	}

	[TestMethod]
	public void ToPascalCaseShouldThrowArgumentNullExceptionWhenInputIsNull()
	{
		string? input = null;
		Assert.ThrowsExactly<ArgumentNullException>(() => _ = input!.ToPascalCase());
	}

	[TestMethod]
	public void ToTitleCaseShouldHandleMultipleSpaces()
	{
		string input = "  the   quick   brown   FOX  ";
		string result = input.ToTitleCase();

		// "FOX" is normalized rather than kept as an acronym, the same as it would be on its own.
		Assert.AreEqual("The Quick Brown Fox", result);
	}

	[TestMethod]
	public void ToLowercaseFirstCharShouldReturnEmptyWhenInputIsEmpty()
	{
		string input = string.Empty;
		string result = input.ToLowercaseFirstChar();
		Assert.AreEqual(string.Empty, result);
	}

	[TestMethod]
	public void ToLowercaseFirstCharShouldHandleSingleCharacter()
	{
		string input = "A";
		string result = input.ToLowercaseFirstChar();
		Assert.AreEqual("a", result);
	}

	[TestMethod]
	public void ToLowercaseFirstCharShouldConvertFirstCharToLowercase()
	{
		string input = "Hello";
		string result = input.ToLowercaseFirstChar();
		Assert.AreEqual("hello", result);
	}

	[TestMethod]
	public void ToUppercaseFirstCharShouldConvertFirstCharToUppercase()
	{
		string input = "hello";
		string result = input.ToUppercaseFirstChar();
		Assert.AreEqual("Hello", result);
	}

	[TestMethod]
	public void ToTitleCaseShouldConvertToTitleCase()
	{
		string input = "the quick Brown FOX";
		string result = input.ToTitleCase();

		// "FOX" is normalized rather than kept as an acronym, the same as it would be on its own.
		Assert.AreEqual("The Quick Brown Fox", result);
	}

	// An all-caps word used to be normalized only when the entire string was all caps, because
	// ToTitleCase tested IsAllCaps against the whole string. The same token therefore converted two
	// different ways depending on its neighbours: "MAX_SIZE" gave "MaxSize" but "set MAX_SIZE" gave
	// "SetMAXSIZE". Each pair below measures a word alone and beside a lowercase one, so a regression
	// to whole-string reasoning fails the second assertion of the pair while the first still passes.

	[TestMethod]
	public void ToTitleCaseShouldNormalizeAnAllCapsWordIndependentlyOfItsNeighbours()
	{
		Assert.AreEqual("Http", "HTTP".ToTitleCase());
		Assert.AreEqual("Parse Http Header", "parse HTTP header".ToTitleCase());
	}

	[TestMethod]
	[DataRow("foo-BAR", "Foo-Bar")]
	[DataRow("FOO-BAR", "Foo-Bar")]
	[DataRow("API-key", "Api-Key")]
	[DataRow("foo.BAR", "Foo.Bar")]
	[DataRow("HELLO\tworld", "Hello\tWorld")]
	[DataRow("HELLO world", "Hello World")]
	[DataRow("DON'T stop", "Don't Stop")]
	public void ToTitleCaseShouldNormalizeAllCapsWordsJoinedByPunctuationOrTabs(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToTitleCase());
	}

	// The lowercase "s" of a possessive made "CEO's" count as mixed case, so it was preserved as an
	// acronym while "CEO" on its own was normalized.

	[TestMethod]
	[DataRow("the CEO office", "The Ceo Office")]
	[DataRow("the CEO's office", "The Ceo's Office")]
	[DataRow("NASA's mission", "Nasa's Mission")]
	[DataRow("O'Neil", "O'neil")]
	public void ToTitleCaseShouldNormalizeAPossessiveAllCapsWordLikeTheWordAlone(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToTitleCase());
	}

	// ToTitleCase used to split before every non-letter, so punctuation became a word of its own and
	// TextInfo.ToTitleCase capitalized the letter after it.

	[TestMethod]
	public void ToTitleCaseShouldKeepACommaWithTheWordBeforeIt()
	{
		Assert.AreEqual("Hello, World", "hello, world".ToTitleCase());
	}

	[TestMethod]
	public void ToTitleCaseShouldKeepAnApostropheInsideItsWord()
	{
		Assert.AreEqual("Don't Stop", "don't stop".ToTitleCase());
	}

	// TextInfo.ToTitleCase only keeps the letter after an ASCII apostrophe lowercase; it treated the
	// typographic apostrophe U+2019 as a separator and gave "Don’T Stop".

	[TestMethod]
	[DataRow("don’t stop", "Don’t Stop")]
	[DataRow("it’s fine", "It’s Fine")]
	[DataRow("’quoted’ word", "’Quoted’ Word")]
	public void ToTitleCaseShouldKeepATypographicApostropheInsideItsWord(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToTitleCase());
	}

	[TestMethod]
	public void ToTitleCaseShouldTreatAnUnderscoreAsAWordSeparator()
	{
		Assert.AreEqual("Foo Bar", "foo_bar".ToTitleCase());
	}

	[TestMethod]
	public void ToTitleCaseShouldKeepOtherPunctuationInPlace()
	{
		Assert.AreEqual("Part 1: Setup", "part 1: setup".ToTitleCase());
		Assert.AreEqual("What's New?", "what's new?".ToTitleCase());
		Assert.AreEqual("(Hello) World", "(Hello) world".ToTitleCase());
	}

	[TestMethod]
	public void ToTitleCaseShouldStillSplitOnCaseChangesAndDigits()
	{
		Assert.AreEqual("Foo Bar", "fooBar".ToTitleCase());
		Assert.AreEqual("Xml Doc", "XMLDoc".ToTitleCase());
		Assert.AreEqual("Abc 123", "abc123".ToTitleCase());
	}

	// A letter after a digit does not start a word: snake_case keeps "1st" whole, so Title, Pascal and
	// Camel case must too, or converting through one case into another changes the words.

	[TestMethod]
	[DataRow("1st place", "1st Place", "1stPlace", "1stPlace", "1st_place")]
	[DataRow("abc123def", "Abc 123def", "Abc123def", "abc123def", "abc_123def")]
	[DataRow("md5hash", "Md 5hash", "Md5hash", "md5hash", "md_5hash")]
	[DataRow("3d model", "3d Model", "3dModel", "3dModel", "3d_model")]
	public void ALetterAfterADigitShouldNotStartANewWord(string input, string title, string pascal, string camel, string snake)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
	}

	// A plural acronym ends in a lowercase "s", which the acronym-tail rule ("XMLDoc" -> "XML Doc") used
	// to read as the start of a capitalised word, splitting "APIs" into "AP Is".

	[TestMethod]
	[DataRow("APIs", "Apis", "apis", "apis", "apis", "APIS", "Apis")]
	[DataRow("URLs", "Urls", "urls", "urls", "urls", "URLS", "Urls")]
	[DataRow("getIDs", "GetIds", "getIds", "get_ids", "get-ids", "GET_IDS", "Get Ids")]
	[DataRow("the URLs list", "TheUrlsList", "theUrlsList", "the_urls_list", "the-urls-list", "THE_URLS_LIST", "The Urls List")]
	[DataRow("PDFsAndDOCs", "PdfsAndDocs", "pdfsAndDocs", "pdfs_and_docs", "pdfs-and-docs", "PDFS_AND_DOCS", "Pdfs And Docs")]
	[DataRow("GUIDs_2", "Guids2", "guids2", "guids_2", "guids-2", "GUIDS_2", "Guids 2")]
	public void APluralAcronymShouldStayOneWord(string input, string pascal, string camel, string snake, string kebab, string macro, string title)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(title, input.ToTitleCase());
	}

	// "Is" and "As" after an acronym or a single capital have the shape of a plural acronym:
	// "UserIDIsValid" read as the plural of "IDI" and fused into "user_idis_valid" (#104).

	[TestMethod]
	[DataRow("UserIDIsValid", "UserIdIsValid", "userIdIsValid", "user_id_is_valid", "user-id-is-valid", "USER_ID_IS_VALID", "User Id Is Valid")]
	[DataRow("URLIsSet", "UrlIsSet", "urlIsSet", "url_is_set", "url-is-set", "URL_IS_SET", "Url Is Set")]
	[DataRow("ConvertIDAsString", "ConvertIdAsString", "convertIdAsString", "convert_id_as_string", "convert-id-as-string", "CONVERT_ID_AS_STRING", "Convert Id As String")]
	[DataRow("getAPIAsJson", "GetApiAsJson", "getApiAsJson", "get_api_as_json", "get-api-as-json", "GET_API_AS_JSON", "Get Api As Json")]
	[DataRow("DOMIsReady", "DomIsReady", "domIsReady", "dom_is_ready", "dom-is-ready", "DOM_IS_READY", "Dom Is Ready")]
	[DataRow("PlayerAIsDead", "PlayerAIsDead", "playerAIsDead", "player_a_is_dead", "player-a-is-dead", "PLAYER_A_IS_DEAD", "Player A Is Dead")]
	public void IsOrAsAfterAnAcronymShouldStartItsOwnWord(string input, string pascal, string camel, string snake, string kebab, string macro, string title)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(title, input.ToTitleCase());
	}

	[TestMethod]
	public void IsAfterASingleCapitalShouldKeepAPascalCaseIdentifierUnchanged()
	{
		Assert.AreEqual("IfXIsNull", "IfXIsNull".ToPascalCase());
		Assert.AreEqual("CheckXIsNull", "check_x_is_null".ToPascalCase());
		Assert.AreEqual("check_x_is_null", "check_x_is_null".ToPascalCase().ToSnakeCase());
	}

	[TestMethod]
	public void APluralAcronymEndingInIOrAFollowedByAWordShouldSplitAsIs()
	{
		// The trade-off of the "Is"/"As" rule: a plural acronym ending in "I" or "A" with another word
		// after it can't be told apart from "Is", so it splits there.
		Assert.AreEqual("ap_is_list", "APIsList".ToSnakeCase());
	}

	[TestMethod]
	[DataRow("HTTPServer", "http_server")]
	[DataRow("XMLDoc", "xml_doc")]
	[DataRow("HTMLParser", "html_parser")]
	[DataRow("ABCdef", "ab_cdef")]
	[DataRow("IOStream", "io_stream")]
	[DataRow("URLsList", "urls_list")]
	public void AnAcronymFollowedByAWordShouldStillSplit(string input, string snake)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
	}

	[TestMethod]
	public void ToPascalCaseShouldNormalizeAnAllCapsWordIndependentlyOfItsNeighbours()
	{
		Assert.AreEqual("MaxSize", "MAX_SIZE".ToPascalCase());
		Assert.AreEqual("SetMaxSize", "set MAX_SIZE".ToPascalCase());
	}

	[TestMethod]
	public void ToCamelCaseShouldNormalizeAnAllCapsWordIndependentlyOfItsNeighbours()
	{
		Assert.AreEqual("url", "URL".ToCamelCase());
		Assert.AreEqual("myUrlHandler", "my URL handler".ToCamelCase());
	}

	[TestMethod]
	public void ToPascalCaseShouldMatchTheAcronymExampleInTheReadme()
	{
		// README.md has documented this result since before the neighbour dependence was found, while
		// the library actually produced "APIResponseURL". Pinning it keeps the two from drifting again.
		Assert.AreEqual("ApiResponseUrl", "API_response_URL".ToPascalCase());
	}

	[TestMethod]
	public void ToPascalCaseShouldAgreeWithToMacroCaseOnWordBoundaries()
	{
		// The macro and snake paths never had the neighbour dependence, so they are the reference the
		// title-case-derived converters are brought back into agreement with.
		Assert.AreEqual("SET_MAX_SIZE", "set MAX_SIZE".ToMacroCase());
		Assert.AreEqual("SetMaxSize", "set MAX_SIZE".ToPascalCase());
	}

	[TestMethod]
	public void ToPascalCaseShouldConvertToPascalCase()
	{
		string input = "the quick brown fox";
		string result = input.ToPascalCase();
		Assert.AreEqual("TheQuickBrownFox", result);
	}

	[TestMethod]
	public void ToCamelCaseShouldConvertToCamelCase()
	{
		string input = "THE QUICK BROWN FOX";
		string result = input.ToCamelCase();
		Assert.AreEqual("theQuickBrownFox", result);
	}

	[TestMethod]
	public void ToSnakeCaseShouldConvertToSnakeCase()
	{
		string input = "TheQuick BrownFox";
		string result = input.ToSnakeCase();
		Assert.AreEqual("the_quick_brown_fox", result);
	}

	[TestMethod]
	public void ToKebabCaseShouldConvertToKebabCase()
	{
		string input = "the quick brown fox";
		string result = input.ToKebabCase();
		Assert.AreEqual("the-quick-brown-fox", result);
	}

	[TestMethod]
	public void ToMacroCaseShouldConvertToMacroCase()
	{
		string input = "the quickBrown Fox";
		string result = input.ToMacroCase();
		Assert.AreEqual("THE_QUICK_BROWN_FOX", result);
	}

	[TestMethod]
	public void ToPascalCaseShouldCollapseSpacesAndBeTrimmed()
	{
		string input = "  the   quick  brown   fox  ";
		string result = input.ToPascalCase();
		Assert.AreEqual("TheQuickBrownFox", result);
	}

	[TestMethod]
	public void ToCamelCaseShouldCollapseSpacesAndBeTrimmed()
	{
		string input = "  THE   QUICK  BROWN   FOX  ";
		string result = input.ToCamelCase();
		Assert.AreEqual("theQuickBrownFox", result);
	}

	[TestMethod]
	public void ToSnakeCaseShouldCollapseSpacesAndBeTrimmed()
	{
		string input = "  the   quick  brown   fox  ";
		string result = input.ToSnakeCase();
		Assert.AreEqual("the_quick_brown_fox", result);
	}

	[TestMethod]
	public void ToKebabCaseShouldCollapseSpacesAndBeTrimmed()
	{
		string input = "  the   quick  brown   fox  ";
		string result = input.ToKebabCase();
		Assert.AreEqual("the-quick-brown-fox", result);
	}

	[TestMethod]
	public void ToMacroCaseShouldCollapseSpacesAndBeTrimmed()
	{
		string input = "  the   quick  brown   fox  ";
		string result = input.ToMacroCase();
		Assert.AreEqual("THE_QUICK_BROWN_FOX", result);
	}

	[TestMethod]
	public void ToMacroCaseShouldCollapseSpacesAndBeTrimmedExtendedUnicode()
	{
		string input = "  den   raske  høye  brune   reven  ";
		string result = input.ToMacroCase();
		Assert.AreEqual("DEN_RASKE_HØYE_BRUNE_REVEN", result);
	}

	[TestMethod]
	public void ToSnakeCaseShouldNotIncludeLeadingOrTrailingSeparators()
	{
		string input = "_privateField-";
		string result = input.ToSnakeCase();
		Assert.AreEqual("private_field", result);
	}

	[TestMethod]
	public void ToKebabCaseShouldNotIncludeLeadingOrTrailingSeparators()
	{
		string input = "_privateField-";
		string result = input.ToKebabCase();
		Assert.AreEqual("private-field", result);
	}

	[TestMethod]
	public void ToMacroCaseShouldNotIncludeLeadingOrTrailingSeparators()
	{
		string input = "_privateField-";
		string result = input.ToMacroCase();
		Assert.AreEqual("PRIVATE_FIELD", result);
	}

	// U+10400 DESERET CAPITAL LONG I and U+10428 DESERET SMALL LONG I are letters outside the
	// Basic Multilingual Plane, so each is a surrogate pair in UTF-16. They are a cased pair,
	// which lets these tests check case mapping as well as preservation.
	private const string DeseretCapitalLongI = "\U00010400";
	private const string DeseretSmallLongI = "\U00010428";

	[TestMethod]
	public void ToSnakeCaseShouldPreserveLettersOutsideTheBasicMultilingualPlane()
	{
		string input = $"{DeseretCapitalLongI}abc";
		string result = input.ToSnakeCase();
		Assert.AreEqual($"{DeseretSmallLongI}abc", result, "A letter outside the BMP must be lowercased, not deleted.");
	}

	[TestMethod]
	public void ToPascalCaseShouldPreserveLettersOutsideTheBasicMultilingualPlane()
	{
		string input = $"set {DeseretCapitalLongI}abc";
		string result = input.ToPascalCase();
		Assert.AreEqual($"Set{DeseretCapitalLongI}abc", result, "A letter outside the BMP must survive the conversion.");
	}

	[TestMethod]
	public void ToMacroCaseShouldTreatAnAstralUppercaseLetterAsAWordBoundary()
	{
		string input = $"abc{DeseretCapitalLongI}def";
		string result = input.ToMacroCase();

		// "abcXdef" breaks before the "X"; an uppercase letter outside the BMP must behave the same.
		Assert.AreEqual($"ABC_{DeseretCapitalLongI}DEF", result);
		Assert.AreEqual("ABC_XDEF", "abcXdef".ToMacroCase(), "The BMP analogue this case is matched against.");
	}

	[TestMethod]
	public void IsAllCapsShouldReturnFalseForAnAstralLowercaseLetter()
	{
		string input = $"HELLO {DeseretSmallLongI}";
		bool result = input.IsAllCaps();
		Assert.IsFalse(result, "A lowercase letter outside the BMP must count as lowercase, not be skipped.");
	}

	[TestMethod]
	public void ToCamelCaseShouldLowercaseAnAstralFirstLetter()
	{
		string input = $"{DeseretCapitalLongI}abc";
		string result = input.ToCamelCase();
		Assert.AreEqual($"{DeseretSmallLongI}abc", result, "A first letter outside the BMP must be lowercased like any other.");
	}

	[TestMethod]
	public void ToCamelCaseShouldLowercaseAnAstralAllCapsFirstWord()
	{
		string input = $"{DeseretCapitalLongI}{DeseretCapitalLongI} foo";
		string result = input.ToCamelCase();
		Assert.AreEqual($"{DeseretSmallLongI}{DeseretSmallLongI}Foo", result);
		Assert.AreEqual("xxFoo", "XX foo".ToCamelCase(), "The BMP analogue this case is matched against.");
	}

	[TestMethod]
	public void ToLowercaseFirstCharShouldLowercaseAnAstralFirstLetter()
	{
		string input = $"{DeseretCapitalLongI}abc";
		string result = input.ToLowercaseFirstChar();
		Assert.AreEqual($"{DeseretSmallLongI}abc", result);
	}

	[TestMethod]
	public void ToUppercaseFirstCharShouldUppercaseAnAstralFirstLetter()
	{
		string input = $"{DeseretSmallLongI}abc";
		string result = input.ToUppercaseFirstChar();
		Assert.AreEqual($"{DeseretCapitalLongI}abc", result);
	}

	[TestMethod]
	[DataRow(" hello", "Hello")]
	[DataRow("\thello", "Hello")]
	[DataRow("  hello  ", "Hello")]
	public void ToUppercaseFirstCharShouldSkipLeadingWhitespace(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToUppercaseFirstChar());
	}

	[TestMethod]
	[DataRow(" Hello", "hello")]
	[DataRow("\tHello", "hello")]
	[DataRow("  Hello  ", "hello")]
	public void ToLowercaseFirstCharShouldSkipLeadingWhitespace(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToLowercaseFirstChar());
	}

	[TestMethod]
	public void FirstCharHelpersShouldCollapseRunsOfSpaces()
	{
		// Documented behaviour: both helpers collapse runs of spaces to one.
		Assert.AreEqual("A b", "a  b".ToUppercaseFirstChar());
		Assert.AreEqual("a b", "A  b".ToLowercaseFirstChar());
	}

	[TestMethod]
	public void ToSnakeCaseShouldStillDropAstralCharactersThatAreNotLetters()
	{
		// U+1F600 GRINNING FACE is a surrogate pair but not a letter, so it is a separator like
		// any other non-alphanumeric. This pins the boundary of the surrogate-pair handling.
		string input = "emoji \U0001F600 here";
		string result = input.ToSnakeCase();
		Assert.AreEqual("emoji_here", result);
	}

	[TestMethod]
	[DataRow("don't stop", "DontStop", "dontStop", "dont_stop", "dont-stop", "DONT_STOP")]
	[DataRow("don\u2019t stop", "DontStop", "dontStop", "dont_stop", "dont-stop", "DONT_STOP")]
	[DataRow("o'neil", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("o\u2019neil", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("O'Neil", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("O\u2019Neil", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("O'NEIL", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("o'NEIL", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("o\u2019NEIL", "Oneil", "oneil", "oneil", "oneil", "ONEIL")]
	[DataRow("we'RE", "Were", "were", "were", "were", "WERE")]
	[DataRow("d'ARTAGNAN", "Dartagnan", "dartagnan", "dartagnan", "dartagnan", "DARTAGNAN")]
	[DataRow("l'API", "Lapi", "lapi", "lapi", "lapi", "LAPI")]
	[DataRow("D'Angelo", "Dangelo", "dangelo", "dangelo", "dangelo", "DANGELO")]
	[DataRow("d'angelo", "Dangelo", "dangelo", "dangelo", "dangelo", "DANGELO")]
	[DataRow("Don'T stop", "DontStop", "dontStop", "dont_stop", "dont-stop", "DONT_STOP")]
	[DataRow("O'Neil's car", "OneilsCar", "oneilsCar", "oneils_car", "oneils-car", "ONEILS_CAR")]
	[DataRow("d'ARTAGNAN's sword", "DartagnansSword", "dartagnansSword", "dartagnans_sword", "dartagnans-sword", "DARTAGNANS_SWORD")]
	[DataRow("D'Artagnan's sword", "DartagnansSword", "dartagnansSword", "dartagnans_sword", "dartagnans-sword", "DARTAGNANS_SWORD")]
	[DataRow("o'NEIL's", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("O'Neil's", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("o\u2019NEIL\u2019s", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("o'NEIL'S", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("o\u2019NEIL\u2019S", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("d'ARTAGNAN'S sword", "DartagnansSword", "dartagnansSword", "dartagnans_sword", "dartagnans-sword", "DARTAGNANS_SWORD")]
	[DataRow("l'API'S", "Lapis", "lapis", "lapis", "lapis", "LAPIS")]
	[DataRow("O'NEIL'S", "Oneils", "oneils", "oneils", "oneils", "ONEILS")]
	[DataRow("McDonald's menu", "McDonaldsMenu", "mcDonaldsMenu", "mc_donalds_menu", "mc-donalds-menu", "MC_DONALDS_MENU")]
	[DataRow("DON'T stop", "DontStop", "dontStop", "dont_stop", "dont-stop", "DONT_STOP")]
	[DataRow("API's", "Apis", "apis", "apis", "apis", "APIS")]
	[DataRow("CEO's office", "CeosOffice", "ceosOffice", "ceos_office", "ceos-office", "CEOS_OFFICE")]
	[DataRow("the CEO's office", "TheCeosOffice", "theCeosOffice", "the_ceos_office", "the-ceos-office", "THE_CEOS_OFFICE")]
	[DataRow("NASA's mission", "NasasMission", "nasasMission", "nasas_mission", "nasas-mission", "NASAS_MISSION")]
	[DataRow("CEO\u2019s office", "CeosOffice", "ceosOffice", "ceos_office", "ceos-office", "CEOS_OFFICE")]
	public void ApostropheWithinWordShouldNotSplitIt(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	// A plural acronym followed by a contraction split inside the acronym: with the apostrophe joined out,
	// "CEOsve" read the "s" as the start of a word, so snake gave "ce_osve" and Pascal "CeOsve" (#159).
	[TestMethod]
	[DataRow("CEOs've", "Ceos've", "Ceosve", "ceosve", "ceosve", "ceosve", "CEOSVE")]
	[DataRow("CEOs\u2019ve", "Ceos\u2019ve", "Ceosve", "ceosve", "ceosve", "ceosve", "CEOSVE")]
	[DataRow("VIPs're here", "Vips're Here", "VipsreHere", "vipsreHere", "vipsre_here", "vipsre-here", "VIPSRE_HERE")]
	[DataRow("VIPs\u2019re here", "Vips\u2019re Here", "VipsreHere", "vipsreHere", "vipsre_here", "vipsre-here", "VIPSRE_HERE")]
	[DataRow("DJs'll play", "Djs'll Play", "DjsllPlay", "djsllPlay", "djsll_play", "djsll-play", "DJSLL_PLAY")]
	[DataRow("DJs\u2019ll play", "Djs\u2019ll Play", "DjsllPlay", "djsllPlay", "djsll_play", "djsll-play", "DJSLL_PLAY")]
	[DataRow("MCs'll", "Mcs'll", "Mcsll", "mcsll", "mcsll", "mcsll", "MCSLL")]
	[DataRow("CEOs'VE", "Ceos've", "Ceosve", "ceosve", "ceosve", "ceosve", "CEOSVE")]
	[DataRow("the VIPs're here", "The Vips're Here", "TheVipsreHere", "theVipsreHere", "the_vipsre_here", "the-vipsre-here", "THE_VIPSRE_HERE")]
	public void PluralAcronymBeforeAContractionShouldStayOneWord(string input, string title, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	// The neighbouring forms #159 must leave as they were.
	[TestMethod]
	[DataRow("APIs", "apis")]
	[DataRow("CEOs", "ceos")]
	[DataRow("CEO's", "ceos")]
	[DataRow("CEOs' office", "ceos_office")]
	[DataRow("VIPS're", "vipsre")]
	[DataRow("Vips're", "vipsre")]
	[DataRow("O'Reilly", "oreilly")]
	[DataRow("UserIDIsValid", "user_id_is_valid")]
	[DataRow("Ms're", "msre")]
	[DataRow("CEOS'VE", "ceosve")]
	public void FormsNextToAPluralAcronymContractionShouldKeepTheirWords(string input, string snake) =>
		Assert.AreEqual(snake, input.ToSnakeCase());

	// A letter number (category Nl), such as the Roman numeral "Ⅻ", is neither a letter nor a digit to char,
	// so every converter but Title replaced it with a space and deleted it: "chapter Ⅻ" gave Pascal
	// "Chapter" and "Ⅻ" gave snake "" (#105). It is now kept and split like a digit.
	[TestMethod]
	[DataRow("chapter Ⅻ", "Chapter Ⅻ", "ChapterⅫ", "chapterⅫ", "chapter_ⅻ", "CHAPTER_Ⅻ")]
	[DataRow("chapterⅫ", "Chapter Ⅻ", "ChapterⅫ", "chapterⅫ", "chapter_ⅻ", "CHAPTER_Ⅻ")]
	[DataRow("Ⅻ", "Ⅻ", "Ⅻ", "ⅻ", "ⅻ", "Ⅻ")]
	[DataRow("ⅫChapter", "Ⅻ Chapter", "ⅫChapter", "ⅻChapter", "ⅻ_chapter", "Ⅻ_CHAPTER")]
	[DataRow("Ⅻth century", "Ⅻth Century", "ⅫthCentury", "ⅻthCentury", "ⅻth_century", "ⅫTH_CENTURY")]
	[DataRow("Henry Ⅷ's reign", "Henry Ⅷ's Reign", "HenryⅧsReign", "henryⅧsReign", "henry_ⅷs_reign", "HENRY_ⅧS_REIGN")]
	[DataRow("level \U00010341 gothic", "Level \U00010341 Gothic", "Level\U00010341Gothic", "level\U00010341Gothic", "level_\U00010341_gothic", "LEVEL_\U00010341_GOTHIC")]
	public void ALetterNumberShouldBeKeptLikeADigit(string input, string title, string pascal, string camel, string snake, string macro)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
		Assert.AreEqual(input.ToPascalCase(), input.ToPascalCase().ToPascalCase());
	}

	// An other number (category No), such as a subscript, superscript, circled number or vulgar fraction, is
	// not a digit to char either, so every converter but Title deleted it like a letter number before #105:
	// "H₂O" gave snake "h_o", and "area_m²" and "area_m" both gave snake "area_m" (#166). It is now kept and
	// split like a digit.
	[TestMethod]
	[DataRow("H₂O", "H ₂ O", "H₂O", "h₂O", "h_₂_o", "H_₂_O")]
	[DataRow("area_m²", "Area M ²", "AreaM²", "areaM²", "area_m_²", "AREA_M_²")]
	[DataRow("½ cup", "½ Cup", "½Cup", "½Cup", "½_cup", "½_CUP")]
	[DataRow("step ①", "Step ①", "Step①", "step①", "step_①", "STEP_①")]
	[DataRow("CO₂_LEVEL", "Co ₂ Level", "Co₂Level", "co₂Level", "co_₂_level", "CO_₂_LEVEL")]
	public void AnOtherNumberShouldBeKeptLikeADigit(string input, string title, string pascal, string camel, string snake, string macro)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase().Replace('_', '-'), input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
		Assert.AreEqual(input.ToPascalCase(), input.ToSnakeCase().ToPascalCase());
	}

	[TestMethod]
	[DataRow("H₂O", "H2O", '₂', '2')]
	[DataRow("area_m²", "area_m2", '²', '2')]
	[DataRow("½ cup", "1 cup", '½', '1')]
	[DataRow("step ①", "step 1", '①', '1')]
	[DataRow("CO₂_LEVEL", "CO2_LEVEL", '₂', '2')]
	public void AnOtherNumberShouldSplitLikeTheDigitItStandsFor(string input, string withDigit, char number, char digit)
	{
		Assert.AreEqual(withDigit.ToTitleCase().Replace(digit, number), input.ToTitleCase());
		Assert.AreEqual(withDigit.ToPascalCase().Replace(digit, number), input.ToPascalCase());
		Assert.AreEqual(withDigit.ToCamelCase().Replace(digit, number), input.ToCamelCase());
		Assert.AreEqual(withDigit.ToSnakeCase().Replace(digit, number), input.ToSnakeCase());
		Assert.AreEqual(withDigit.ToKebabCase().Replace(digit, number), input.ToKebabCase());
		Assert.AreEqual(withDigit.ToMacroCase().Replace(digit, number), input.ToMacroCase());
	}

	[TestMethod]
	public void ANameWithAnOtherNumberShouldNotCollideWithTheNameWithoutIt()
	{
		Assert.AreNotEqual("area_m".ToSnakeCase(), "area_m²".ToSnakeCase());
		Assert.AreNotEqual("H_O".ToPascalCase(), "H₂O".ToPascalCase());
	}

	// A contraction with two apostrophes split after its first suffix when a capital came before the first
	// one: only that suffix was uppercased, so "I'd've" became "IDve" and then "I Dve" (#109).
	[TestMethod]
	[DataRow("I'd've", "i'd've")]
	[DataRow("I\u2019d\u2019ve", "i\u2019d\u2019ve")]
	[DataRow("Y'all'd", "y'all'd")]
	[DataRow("Y'all'd've", "y'all'd've")]
	[DataRow("rock'N'roll", "rock'n'roll")]
	[DataRow("a'B'c", "a'b'c")]
	[DataRow("CEO's's", "ceo's's")]
	public void AContractionWithSeveralApostrophesShouldConvertLikeItsLowercaseForm(string input, string lowercase)
	{
		Assert.AreEqual(lowercase.ToPascalCase(), input.ToPascalCase());
		Assert.AreEqual(lowercase.ToCamelCase(), input.ToCamelCase());
		Assert.AreEqual(lowercase.ToSnakeCase(), input.ToSnakeCase());
		Assert.AreEqual(lowercase.ToKebabCase(), input.ToKebabCase());
		Assert.AreEqual(lowercase.ToMacroCase(), input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
	}

	[TestMethod]
	[DataRow("I'd've", "Idve", "idve", "idve", "IDVE")]
	[DataRow("Y'all'd", "Yalld", "yalld", "yalld", "YALLD")]
	public void AContractionWithSeveralApostrophesShouldStayOneWord(string input, string pascal, string camel, string snake, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	// An apostrophe after a digit split the word, so the plural "1990's" lost its "s" to a word of its own:
	// snake "the_1990_s", Pascal "The1990S", Title "The 1990'S" (#154).
	[TestMethod]
	[DataRow("the 1990's", "The 1990's", "The1990s", "the1990s", "the_1990s", "THE_1990S")]
	[DataRow("the 90\u2019s", "The 90\u2019s", "The90s", "the90s", "the_90s", "THE_90S")]
	[DataRow("4's and 5's", "4's And 5's", "4sAnd5s", "4sAnd5s", "4s_and_5s", "4S_AND_5S")]
	[DataRow("1990's", "1990's", "1990s", "1990s", "1990s", "1990S")]
	[DataRow("80's music", "80's Music", "80sMusic", "80sMusic", "80s_music", "80S_MUSIC")]
	public void ApostropheAfterADigitShouldNotSplitTheWord(string input, string title, string pascal, string camel, string snake, string macro)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
	}

	// A single capital after a digit starts a word ("4K price" -> "4_k_price"), but before an in-word
	// apostrophe snake, Pascal, camel and MACRO uppercased the suffix onto it ("4KS"), which read as an
	// all-caps run that stays in the digit's word, while Title still broke before the capital. Converting
	// through Title case then changed the words: "4K's price" gave snake "4ks_price" but "4_ks_price" (#161).
	[TestMethod]
	[DataRow("4K's price", "4 K's Price", "4KsPrice", "4KsPrice", "4_ks_price", "4_KS_PRICE")]
	[DataRow("3D's model", "3 D's Model", "3DsModel", "3DsModel", "3_ds_model", "3_DS_MODEL")]
	[DataRow("B2B's growth", "B 2 B's Growth", "B2BsGrowth", "b2BsGrowth", "b_2_bs_growth", "B_2_BS_GROWTH")]
	[DataRow("3D\u2019s model", "3 D\u2019s Model", "3DsModel", "3DsModel", "3_ds_model", "3_DS_MODEL")]
	[DataRow("4K'ers", "4 K'ers", "4Kers", "4Kers", "4_kers", "4_KERS")]
	public void ASingleCapitalAfterADigitBeforeAnApostropheShouldSplitTheSameEverywhere(string input, string title, string pascal, string camel, string snake, string macro)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
	}

	// The #161 fix covered only a lowercase suffix. In all-caps text the suffix is a capital too, and the
	// converters that drop the apostrophe still joined it onto the single capital ("4K'S" -> "4KS"), so the
	// run stayed in the digit's word while Title case broke before the capital (#174).
	[TestMethod]
	[DataRow("4K'S price", "4K's price", "4_ks_price")]
	[DataRow("3D'S MODEL", "3D's model", "3_ds_model")]
	[DataRow("B2B'S GROWTH", "B2B's growth", "b_2_bs_growth")]
	[DataRow("3D’S MODEL", "3D’s model", "3_ds_model")]
	[DataRow("名K'S list", "名K's list", "名_ks_list")]
	public void AnAllCapsSuffixAfterASingleCapitalAfterADigitShouldSplitLikeALowercaseOne(string input, string lowercaseSuffixForm, string snake)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(lowercaseSuffixForm.ToSnakeCase(), input.ToSnakeCase());
		Assert.AreEqual(lowercaseSuffixForm.ToPascalCase(), input.ToPascalCase());
		Assert.AreEqual(lowercaseSuffixForm.ToMacroCase(), input.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
	}

	// A run of two or more capitals after a digit stays in the digit's word, apostrophe or not, and a single
	// capital after a caseless letter splits off the same way as one after a digit.
	[TestMethod]
	[DataRow("4KB's size")]
	[DataRow("名K's list")]
	[DataRow("the 1990's")]
	[DataRow("4's and 5's")]
	public void AnApostropheAfterADigitWordShouldKeepConvertersAgreeing(string input)
	{
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
	}

	// An apostrophe after a decomposed accent ("e" + U+0301) followed the combining mark rather than its
	// base letter, so it split the word: NFD "café's menu" gave "café_s_menu" where NFC gave "cafés_menu".
	[TestMethod]
	[DataRow("cafe\u0301's menu", "caf\u00e9's menu")]
	[DataRow("cafe\u0301\u2019s menu", "caf\u00e9\u2019s menu")]
	[DataRow("CAFE\u0301'S menu", "CAF\u00c9'S menu")]
	[DataRow("CAFE\u0301's menu", "CAF\u00c9's menu")]
	[DataRow("Ne\u0301'Ville", "N\u00e9'Ville")]
	public void AnApostropheAfterACombiningMarkShouldConvertLikeItsComposedSpelling(string decomposed, string composed)
	{
		// The test host runs with invariant globalization, where string.Normalize is unavailable, so the
		// composed accent is spelled out and swapped back in to compare.
		static string Compose(string text) => text.Replace("e\u0301", "\u00e9", StringComparison.Ordinal).Replace("E\u0301", "\u00c9", StringComparison.Ordinal);

		Assert.AreEqual(composed.ToPascalCase(), Compose(decomposed.ToPascalCase()));
		Assert.AreEqual(composed.ToCamelCase(), Compose(decomposed.ToCamelCase()));
		Assert.AreEqual(composed.ToSnakeCase(), Compose(decomposed.ToSnakeCase()));
		Assert.AreEqual(composed.ToKebabCase(), Compose(decomposed.ToKebabCase()));
		Assert.AreEqual(composed.ToMacroCase(), Compose(decomposed.ToMacroCase()));
		Assert.AreEqual(composed.ToTitleCase(), Compose(decomposed.ToTitleCase()));
	}

	// A capital after an apostrophe looked at the code unit after it to decide whether to lowercase it,
	// which in NFD text is the capital's own accent, so "L'E\u0301te\u0301" split into "l_été" where NFC
	// "L'Été" gave "lété". The letter-run checks also ended at the first combining mark.
	[TestMethod]
	[DataRow("L'E\u0301te\u0301", "L'\u00c9t\u00e9")]
	[DataRow("D'A\u0301ngelo", "D'\u00c1ngelo")]
	[DataRow("L'E\u0301conomie", "L'\u00c9conomie")]
	[DataRow("s'SE\u0301e\u0301", "s'S\u00c9\u00e9")]
	public void ACapitalAfterAnApostropheShouldConvertLikeItsComposedSpellingWhenDecomposed(string decomposed, string composed)
	{
		// The test host runs with invariant globalization, where string.Normalize is unavailable, so the
		// composed accents are spelled out and swapped back in to compare.
		static string Compose(string text) => text
			.Replace("e\u0301", "\u00e9", StringComparison.Ordinal)
			.Replace("E\u0301", "\u00c9", StringComparison.Ordinal)
			.Replace("a\u0301", "\u00e1", StringComparison.Ordinal)
			.Replace("A\u0301", "\u00c1", StringComparison.Ordinal);

		Assert.AreEqual(composed.ToPascalCase(), Compose(decomposed.ToPascalCase()));
		Assert.AreEqual(composed.ToCamelCase(), Compose(decomposed.ToCamelCase()));
		Assert.AreEqual(composed.ToSnakeCase(), Compose(decomposed.ToSnakeCase()));
		Assert.AreEqual(composed.ToKebabCase(), Compose(decomposed.ToKebabCase()));
		Assert.AreEqual(composed.ToMacroCase(), Compose(decomposed.ToMacroCase()));
		Assert.AreEqual(composed.ToTitleCase(), Compose(decomposed.ToTitleCase()));
	}

	[TestMethod]
	[DataRow("L'E\u0301te\u0301", "le\u0301te\u0301")]
	[DataRow("D'A\u0301ngelo", "da\u0301ngelo")]
	[DataRow("L'E\u0301conomie", "le\u0301conomie")]
	public void ADecomposedCapitalAfterAnApostropheShouldNotSplitTheWord(string input, string snake)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
	}

	// A format character inside a word (ZWNJ in Persian spelling, ZWJ in an Indic conjunct, a soft hyphen)
	// was turned into a word break, so one word became two: "co\u00ADoperate" gave "CoOperate".
	[TestMethod]
	[DataRow("\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645")]
	[DataRow("\u0915\u094D\u200D\u0937", "\u0915\u094D\u200D\u0937", "\u0915\u094D\u200D\u0937", "\u0915\u094D\u200D\u0937")]
	[DataRow("co\u00ADoperate", "Co\u00ADoperate", "co\u00ADoperate", "CO\u00ADOPERATE")]
	public void AFormatCharacterInsideAWordShouldNotSplitIt(string word, string title, string lower, string upper)
	{
		Assert.AreEqual(title, word.ToTitleCase());
		Assert.AreEqual(title, word.ToPascalCase());
		Assert.AreEqual(lower, word.ToCamelCase());
		Assert.AreEqual(lower, word.ToSnakeCase());
		Assert.AreEqual(lower, word.ToKebabCase());
		Assert.AreEqual(upper, word.ToMacroCase());
	}

	[TestMethod]
	[DataRow("co\u00ADoperate now", "Co\u00ADoperate Now", "co\u00ADoperate_now")]
	[DataRow("\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645 test", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645 Test", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645_test")]
	public void AFormatCharacterInsideAWordShouldStayInThatWord(string input, string title, string snake)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("foo\u200Bbar", "foo_bar")]
	[DataRow("\u00ADfoo bar\u00AD", "foo_bar")]
	[DataRow("foo \u200C bar", "foo_bar")]
	public void AFormatCharacterNotBetweenLettersShouldStillSeparateWords(string input, string snake)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("cafe\u0301's menu", "cafe\u0301s_menu")]
	[DataRow("cafe\u0301\u2019s menu", "cafe\u0301s_menu")]
	public void AnApostropheAfterACombiningMarkShouldNotSplitTheWord(string input, string snake)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("'quoted' word", "quoted_word")]
	[DataRow("\u2019quoted\u2019 word", "quoted_word")]
	[DataRow("rock 'n' roll", "rock_n_roll")]
	public void ApostropheNotBetweenLettersShouldStillSeparateWords(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("O'Neil", "o'neil")]
	[DataRow("D'Angelo", "d'angelo")]
	[DataRow("Don'T", "don't")]
	[DataRow("o'NEIL", "o'neil")]
	[DataRow("l'API", "l'api")]
	public void ACapitalisedApostropheNameShouldConvertLikeItsLowercaseSpelling(string input, string lowercase)
	{
		Assert.AreEqual(lowercase.ToSnakeCase(), input.ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToTitleCase().ToSnakeCase());
	}

	// "ß" and "ﬁ" are lowercase letters with no single-character uppercase form, so they survive
	// ToMacroCase. They used to read as lowercase when that output was converted again, which split
	// "STRAßE" into "STR Aß E" and kept IsAllCaps from recognizing it.

	[TestMethod]
	[DataRow("straße")]
	[DataRow("maßnahmeLimit")]
	[DataRow("MAX_GRÖßE")]
	[DataRow("ﬁle")]
	public void ToMacroCaseShouldBeIdempotentForLowercaseLettersWithNoUppercaseForm(string input)
	{
		string once = input.ToMacroCase();
		Assert.AreEqual(once, once.ToMacroCase());
	}

	[TestMethod]
	public void AnAllCapsWordContainingSharpSShouldStayOneWord()
	{
		Assert.AreEqual("STRAßE", "straße".ToMacroCase());
		Assert.AreEqual("straße", "STRAßE".ToSnakeCase());
		Assert.AreEqual("Straße", "STRAßE".ToPascalCase());
		Assert.AreEqual("Straße", "STRAßE".ToTitleCase());
		Assert.AreEqual("maßnahme", "MAßNAHME".ToSnakeCase());
		Assert.AreEqual("maxGröße", "MAX_GRÖßE".ToCamelCase());
		Assert.AreEqual("maßnahme_limit", "maßnahmeLimit".ToMacroCase().ToSnakeCase());
		Assert.AreEqual("ﬁLE", "ﬁle".ToMacroCase().ToMacroCase());
	}

	// "ℝ", "ℂ", "ℕ" and the Mathematical Alphanumeric capitals such as "𝐀" are uppercase letters with no
	// lowercase form. At the end of an acronym they used to be lowercased with it and survive, so the
	// output had a lowercase letter before a capital and split there when converted again: "APIℝ" gave
	// "apiℝ", then "api_ℝ". Such a letter is now a word of its own, as it already was after "foo".

	[TestMethod]
	[DataRow("APIℝ", "api_ℝ")]
	[DataRow("IDℂ", "id_ℂ")]
	[DataRow("HTTPℕ", "http_ℕ")]
	[DataRow("AB𝐀", "ab_𝐀")]
	[DataRow("fooℝ", "foo_ℝ")]
	public void AnUppercaseLetterWithNoLowercaseFormShouldBeAWordOfItsOwnAfterAnAcronym(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToSnakeCase());
		Assert.AreEqual(expected, expected.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("APIℝ")]
	[DataRow("URLℝ")]
	[DataRow("IDℂ")]
	[DataRow("HTTPℕ")]
	[DataRow("AB𝐀")]
	public void ConversionsShouldBeIdempotentForAnAcronymEndingInAnUppercaseLetterWithNoLowercaseForm(string input)
	{
		string snake = input.ToSnakeCase();
		Assert.AreEqual(snake, snake.ToSnakeCase());

		string kebab = input.ToKebabCase();
		Assert.AreEqual(kebab, kebab.ToKebabCase());

		string title = input.ToTitleCase();
		Assert.AreEqual(title, title.ToTitleCase());

		string macro = input.ToMacroCase();
		Assert.AreEqual(macro, macro.ToMacroCase());
	}

	[TestMethod]
	public void SnakeKebabAndMacroShouldAgreeWhereAnAcronymEndingInDoubleStruckRSplits()
	{
		Assert.AreEqual("api_ℝ", "APIℝ".ToSnakeCase());
		Assert.AreEqual("api-ℝ", "APIℝ".ToKebabCase());
		Assert.AreEqual("API_ℝ", "APIℝ".ToMacroCase());
		Assert.AreEqual("API_ℝ", "APIℝ".ToSnakeCase().ToMacroCase());
		Assert.AreEqual("Url ℝ", "URLℝ".ToTitleCase());
	}

	[TestMethod]
	public void ALowercaseWordEndingInSharpSShouldStillSplitBeforeACapital()
	{
		Assert.AreEqual("groß_foo", "großFoo".ToSnakeCase());
	}

	// A capital followed only by such letters, as in "Oﬀ", "Xß" or "GROß", is still an uppercase run,
	// so a capitalised word after it starts a new word (#140). Otherwise PascalCase merged the next
	// word into it when converted again: "OﬀSwitch" became "Oﬀswitch".

	[TestMethod]
	[DataRow("oﬀ switch")]
	[DataRow("the oﬀ state")]
	[DataRow("aßBar")]
	[DataRow("GROßBar")]
	public void ToPascalCaseShouldBeIdempotentAfterACapitalFollowedByLettersWithNoUppercaseForm(string input)
	{
		string once = input.ToPascalCase();
		Assert.AreEqual(once, once.ToPascalCase());
		Assert.AreEqual(input.ToCamelCase(), input.ToCamelCase().ToCamelCase());
	}

	[TestMethod]
	public void ACapitalisedWordAfterAnUppercaseRunEndingInSharpSOrALigatureShouldSplit()
	{
		Assert.AreEqual("OﬀSwitch", "oﬀ switch".ToPascalCase());
		Assert.AreEqual("oﬀ_switch", "oﬀ switch".ToPascalCase().ToSnakeCase());
		Assert.AreEqual("the_oﬀ_state", "the oﬀ state".ToPascalCase().ToSnakeCase());
		Assert.AreEqual("AßBar", "aßBar".ToPascalCase());
		Assert.AreEqual("groß_bar", "GROßBar".ToSnakeCase());
		Assert.AreEqual("GroßBar", "GROßBar".ToPascalCase());
	}

	[TestMethod]
	public void ALigatureWithNoCasedLetterBeforeItShouldNotSplitFromTheCapitalAfterIt()
	{
		Assert.AreEqual("ﬁdoc", "ﬁDoc".ToSnakeCase());
	}

	[TestMethod]
	public void IsAllCapsShouldIgnoreLowercaseLettersWithNoUppercaseForm()
	{
		Assert.IsTrue("STRAßE".IsAllCaps());
		Assert.IsFalse("Straße".IsAllCaps());
	}

	// .NET's invariant casing leaves "İ" (U+0130) and "ı" (U+0131) unmapped. Unicode's simple mappings
	// are "İ" -> "i" and "ı" -> "I", and without them the output breaks its own case style's rule.

	[TestMethod]
	[DataRow("İzmir city", "İzmirCity", "izmirCity", "izmir_city", "izmir-city", "İZMIR_CITY")]
	[DataRow("İZMİR", "İzmir", "izmir", "izmir", "izmir", "İZMİR")]
	public void DottedCapitalIShouldBeCaseMapped(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	[TestMethod]
	[DataRow("kırmızı", "Kırmızı", "KIRMIZI")]
	[DataRow("ılık su", "IlıkSu", "ILIK_SU")]
	public void DotlessSmallIShouldBeCaseMapped(string input, string pascal, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	[TestMethod]
	public void DottedCapitalIAndDotlessSmallIShouldBeCaseMappedInTheFirstCharHelpersAndTitleCase()
	{
		Assert.AreEqual("istanbul", "İstanbul".ToLowercaseFirstChar());
		Assert.AreEqual("Ilık su", "ılık su".ToUppercaseFirstChar());
		Assert.AreEqual("Ilık Su", "ılık su".ToTitleCase());
		Assert.AreEqual("İzmir", "İZMİR".ToTitleCase());
	}

	[TestMethod]
	[DataRow("kırmızı")]
	[DataRow("İzmir city")]
	[DataRow("ılık su")]
	public void ToMacroCaseShouldBeIdempotentForDottedAndDotlessI(string input)
	{
		string once = input.ToMacroCase();
		Assert.AreEqual(once, once.ToMacroCase());
	}

	// Uppercasing and lowering again is not an identity for some lowercase letters: final sigma "ς"
	// comes back as "σ", and the micro sign "µ" (U+00B5) as the Greek "μ" (U+03BC).

	[TestMethod]
	[DataRow("λόγος", "λόγος", "λόγος")]
	[DataRow("already_snake_ς", "already_snake_ς", "already-snake-ς")]
	[DataRow("µs delay", "µs_delay", "µs-delay")]
	[DataRow("ſtraße", "ſtraße", "ſtraße")]
	[DataRow("kırmızı", "kırmızı", "kırmızı")]
	public void ToSnakeCaseAndToKebabCaseShouldKeepLowercaseLetters(string input, string snake, string kebab)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(snake, snake.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("µs delay", "µsDelay")]
	[DataRow("ςx", "ςx")]
	[DataRow("ılık su", "ılıkSu")]
	public void ToCamelCaseShouldKeepALowercaseFirstLetter(string input, string camel) =>
		Assert.AreEqual(camel, input.ToCamelCase());

	[TestMethod]
	public void IsAllCapsShouldTreatDotlessSmallIAsLowercase()
	{
		Assert.IsFalse("ı".IsAllCaps());
		Assert.IsFalse("KıRMıZı".IsAllCaps());
		Assert.IsTrue("İZMİR".IsAllCaps());
	}

	// A combining mark belongs to the letter before it, and a decimal digit from any script is a digit.
	// Both used to be replaced with a space, which broke Devanagari words apart at every vowel sign and
	// dropped the accents of decomposed (NFD) Latin text and the digits of Arabic-Indic numbers.

	[TestMethod]
	[DataRow("हिन्दी भाषा", "हिन्दीभाषा", "हिन्दीभाषा", "हिन्दी_भाषा", "हिन्दी-भाषा", "हिन्दी_भाषा")]
	[DataRow("éclair", "Éclair", "éclair", "éclair", "éclair", "ÉCLAIR")]
	[DataRow("café au lait", "CaféAuLait", "caféAuLait", "café_au_lait", "café-au-lait", "CAFÉ_AU_LAIT")]
	[DataRow("x١٢٣ y", "X١٢٣Y", "x١٢٣Y", "x_١٢٣_y", "x-١٢٣-y", "X_١٢٣_Y")]
	[DataRow("x१२३ y", "X१२३Y", "x१२३Y", "x_१२३_y", "x-१२३-y", "X_१२३_Y")]
	public void CombiningMarksAndNonAsciiDigitsShouldBeKept(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(snake, input.ToMacroCase().ToSnakeCase());
	}

	// A caseless script such as Devanagari has no capital to mark a word in PascalCase, so only cased
	// text can round-trip through it.

	[TestMethod]
	[DataRow("e\u0301clair")]
	[DataRow("cafe\u0301 au lait")]
	[DataRow("x\u0661\u0662\u0663 y")]
	public void CasedTextWithCombiningMarksOrNonAsciiDigitsShouldRoundTripThroughPascalCase(string input)
	{
		Assert.AreEqual(input.ToSnakeCase(), input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
	}

	[TestMethod]
	public void ANonAsciiDigitAfterALetterShouldStartANewWordInSnakeCase()
	{
		Assert.AreEqual("x_١٢٣y", "x١٢٣y".ToSnakeCase());
	}

	[TestMethod]
	[DataRow("ÉCLAIR", "éclair")]
	[DataRow("CAFÉ AU LAIT", "café au lait")]
	public void AnAllCapsWordWithACombiningMarkShouldConvertLikeItsLowercaseSpelling(string input, string lowercase)
	{
		Assert.AreEqual(lowercase.ToPascalCase(), input.ToPascalCase());
		Assert.AreEqual(lowercase.ToTitleCase(), input.ToTitleCase());
	}

	[TestMethod]
	public void ACapitalAfterACombiningMarkShouldStartANewWord()
	{
		Assert.AreEqual("café_bar", "caféBar".ToSnakeCase());
		Assert.AreEqual("été_xml_doc", "étéXMLDoc".ToSnakeCase());
	}

	// The acronym-tail rule looked at the code point straight after a capital to see whether a lowercase
	// letter followed. In NFD that is the combining mark of an accented capital ("E" + U+0301), so the
	// acronym merged into the next word: NFD "getIDÉtat" gave "get_idétat" where NFC gave "get_id_état".
	[TestMethod]
	[DataRow("getIDE\u0301tat", "getID\u00c9tat")]
	[DataRow("XMLE\u0301tude", "XML\u00c9tude")]
	[DataRow("IDs\u0301", "ID\u015b")]
	public void AnAccentedCapitalAfterAnAcronymShouldConvertLikeItsComposedSpelling(string decomposed, string composed)
	{
		// The test host runs with invariant globalization, where string.Normalize is unavailable, so the
		// composed letters are spelled out and swapped back in to compare.
		static string Compose(string text) => text
			.Replace("E\u0301", "\u00c9", StringComparison.Ordinal)
			.Replace("e\u0301", "\u00e9", StringComparison.Ordinal)
			.Replace("S\u0301", "\u015a", StringComparison.Ordinal)
			.Replace("s\u0301", "\u015b", StringComparison.Ordinal);

		Assert.AreEqual(composed.ToPascalCase(), Compose(decomposed.ToPascalCase()));
		Assert.AreEqual(composed.ToCamelCase(), Compose(decomposed.ToCamelCase()));
		Assert.AreEqual(composed.ToSnakeCase(), Compose(decomposed.ToSnakeCase()));
		Assert.AreEqual(composed.ToKebabCase(), Compose(decomposed.ToKebabCase()));
		Assert.AreEqual(composed.ToMacroCase(), Compose(decomposed.ToMacroCase()));
		Assert.AreEqual(composed.ToTitleCase(), Compose(decomposed.ToTitleCase()));
	}

	[TestMethod]
	[DataRow("getIDE\u0301tat", "get_id_e\u0301tat", "GetIdE\u0301tat")]
	[DataRow("XMLE\u0301tude", "xml_e\u0301tude", "XmlE\u0301tude")]
	public void AnAcronymBeforeADecomposedAccentedWordShouldSplitFromIt(string input, string snake, string pascal)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
	}

	// Adjacent one-letter words would join into a run of capitals ("VectorXY") that reads back as one
	// all-caps word, so every one-letter word after the first in a run is lowercased instead.
	[TestMethod]
	[DataRow("vector x y", "VectorXy", "vectorXy")]
	[DataRow("a b c", "Abc", "abc")]
	[DataRow("x_y", "Xy", "xy")]
	public void AdjacentOneLetterWordsShouldConvertToOutputThatConvertsBackToItself(string input, string pascal, string camel)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(pascal, input.ToPascalCase().ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(camel, input.ToCamelCase().ToCamelCase());
	}

	// "Y名" is not a one-letter word, but its only cased letter is its capital, so after a capital
	// one-letter word it would join into "XY名", which reads back as one all-caps word.
	[TestMethod]
	[DataRow("vector x y名", "VectorXy名", "vectorXy名")]
	[DataRow("x y名前", "Xy名前", "xy名前")]
	[DataRow("a B名", "Ab名", "ab名")]
	[DataRow("point x y座標", "PointXy座標", "pointXy座標")]
	[DataRow("a é用", "Aé用", "aé用")]
	[DataRow("vector x y", "VectorXy", "vectorXy")]
	public void AOneLetterWordBeforeACapitalAndCaselessLettersShouldConvertToOutputThatConvertsBackToItself(string input, string pascal, string camel)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(pascal, input.ToPascalCase().ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(camel, input.ToCamelCase().ToCamelCase());
		Assert.AreEqual(input.ToPascalCase().ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
	}

	[TestMethod]
	public void AdjacentOneLetterWordsShouldFoldTogetherThroughPascalCase()
	{
		// The boundary between adjacent one-letter words is lost by design; a lone one is kept.
		Assert.AreEqual("vector_xy", "vector_x_y".ToPascalCase().ToSnakeCase());
		Assert.AreEqual("get_a_value", "get_a_value".ToPascalCase().ToSnakeCase());
	}

	// A capital one-letter word before a two-letter word ending in "s" would join into "NMs", which
	// reads back as a plural acronym, so the two-letter word is lowercased instead.
	[TestMethod]
	[DataRow("wait_n_ms", "WaitNms", "waitNms")]
	[DataRow("timeout_in_n_ms", "TimeoutInNms", "timeoutInNms")]
	[DataRow("check_x_is", "CheckXis", "checkXis")]
	[DataRow("sort_by_x_as", "SortByXas", "sortByXas")]
	[DataRow("plot_t_vs", "PlotTvs", "plotTvs")]
	[DataRow("n_ms", "Nms", "nms")]
	[DataRow("wait_n_ms_total", "WaitNmsTotal", "waitNmsTotal")]
	public void AOneLetterWordBeforeAPluralLookingWordShouldConvertToOutputThatConvertsBackToItself(string input, string pascal, string camel)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(pascal, input.ToPascalCase().ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(camel, input.ToCamelCase().ToCamelCase());
	}

	[TestMethod]
	public void APluralLookingWordShouldKeepItsCapitalWhenNoOneLetterWordPrecedesIt()
	{
		Assert.AreEqual("WaitMs", "wait_ms".ToPascalCase());
		Assert.AreEqual("Wait2Ms", "wait_2_ms".ToPascalCase());
		Assert.AreEqual("VectorXyMs", "vector_x_y_ms".ToPascalCase());
		Assert.AreEqual("VectorXyMs", "vector_x_y_ms".ToPascalCase().ToPascalCase());
		Assert.AreEqual("wait_nms", "wait_n_ms".ToPascalCase().ToSnakeCase());
		Assert.AreEqual("WAIT_N_MS", "wait_n_ms".ToMacroCase());
	}

	// A caseless letter (Han, kana, Hangul) has no lowercase form, so it must not make a Latin
	// acronym joined to it look "not all caps" and skip the acronym's normalization.
	[TestMethod]
	[DataRow("API名", "Api名", "api名", "Api名")]
	[DataRow("SQL文", "Sql文", "sql文", "Sql文")]
	[DataRow("URLの取得", "Urlの取得", "urlの取得", "Urlの取得")]
	[DataRow("HTTP요청", "Http요청", "http요청", "Http요청")]
	public void AnAcronymJoinedToCaselessLettersShouldBeNormalized(string input, string pascal, string camel, string title)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(input.ToSnakeCase(), input.ToCamelCase().ToSnakeCase());
		Assert.AreEqual(input.ToPascalCase(), input.ToSnakeCase().ToPascalCase());
	}

	// MACRO_CASE uppercases the Latin letters after a caseless letter, so "用户id" becomes "用户ID". That run
	// of capitals has to stay in the caseless letter's word, or converting the output again splits it.
	[TestMethod]
	[DataRow("用户id")]
	[DataRow("用户ID")]
	[DataRow("ユーザーname")]
	[DataRow("ユーザーNAME")]
	[DataRow("名abc")]
	[DataRow("名ABC")]
	public void MacroCaseOutputAfterCaselessLettersShouldConvertBackToItself(string input)
	{
		string macro = input.ToMacroCase();
		Assert.AreEqual(macro, macro.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), macro.ToSnakeCase());
	}

	[TestMethod]
	public void ACapitalisedWordAfterCaselessLettersShouldStillStartANewWord()
	{
		Assert.AreEqual("用户id", "用户ID".ToSnakeCase());
		Assert.AreEqual("用户id", "用户id".ToSnakeCase());
		Assert.AreEqual("名_abc", "名Abc".ToSnakeCase());
		Assert.AreEqual("用户_id_name", "用户IdName".ToSnakeCase());
	}

	[TestMethod]
	public void IsAllCapsShouldIgnoreCaselessLetters()
	{
		Assert.IsTrue("API名".IsAllCaps());
		Assert.IsTrue("名".IsAllCaps());
		Assert.IsFalse("Api名".IsAllCaps());
		Assert.IsFalse("\u01C5".IsAllCaps());
	}

	// A letter after a digit stays in the digit's word (#78). MACRO_CASE uppercases those letters,
	// so a run of capitals after a digit that ends the word must stay in it too, or MACRO_CASE output
	// gains a boundary every time it is converted again.
	[TestMethod]
	[DataRow("1st place")]
	[DataRow("2fa code")]
	[DataRow("win32api")]
	[DataRow("123abc")]
	public void MacroCaseOutputWithLettersAfterADigitShouldConvertBackToItself(string input)
	{
		string macro = input.ToMacroCase();
		Assert.AreEqual(macro, macro.ToMacroCase());
		Assert.AreEqual(input.ToSnakeCase(), macro.ToSnakeCase());
		Assert.AreEqual(input.ToPascalCase(), macro.ToPascalCase());
	}

	// A single capital after a digit starts a word ("4K price" -> "4_k_price"), so the one letter MACRO_CASE
	// uppercases after a digit splits off when its output is converted again. The README and ToMacroCase
	// document this rather than change the split (#124); this pins the documented behaviour.
	[TestMethod]
	[DataRow("vector2d", "VECTOR_2D", "VECTOR_2_D", "vector_2d", "vector_2_d")]
	[DataRow("texture_2d", "TEXTURE_2D", "TEXTURE_2_D", "texture_2d", "texture_2_d")]
	[DataRow("3d model", "3D_MODEL", "3_D_MODEL", "3d_model", "3_d_model")]
	public void MacroCaseOutputWithOneLetterAfterADigitSplitsThatLetterOffWhenConvertedAgain(string input, string macro, string macroAgain, string snake, string snakeOfMacro)
	{
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(macroAgain, macro.ToMacroCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(snakeOfMacro, macro.ToSnakeCase());
	}

	[TestMethod]
	public void PascalCaseWithOneCapitalAfterADigitSplitsThatCapitalOff() =>
		Assert.AreEqual("texture_2_d", "Texture2D".ToSnakeCase());

	[TestMethod]
	public void ACapitalisedWordAfterADigitShouldStillStartANewWord()
	{
		Assert.AreEqual("1st_place", "1ST_PLACE".ToSnakeCase());
		Assert.AreEqual("utf_8_string", "UTF8String".ToSnakeCase());
		Assert.AreEqual("win_32_api", "Win32Api".ToSnakeCase());
		Assert.AreEqual("win_32api", "Win32API".ToSnakeCase());
	}

	// Unicode's full lowercase mapping turns a word-final "Σ" into the final sigma "ς"; the invariant
	// mapping always gives the medial "σ". Lowercase Greek input already kept its "ς" (#84), so all-caps
	// input has to produce it too, or the same word converts differently from its MACRO_CASE spelling.
	[TestMethod]
	[DataRow("ΛΟΓΟΣ", "λογος", "λογος", "Λογος", "λογος", "Λογος")]
	[DataRow("ΟΔΟΣ ΣΤΑΘΜΟΣ", "οδος_σταθμος", "οδος-σταθμος", "ΟδοςΣταθμος", "οδοςΣταθμος", "Οδος Σταθμος")]
	[DataRow("ΑΣ_Β", "ας_β", "ας-β", "ΑςΒ", "αςΒ", "Ας Β")]
	[DataRow("ΣΑΣ", "σας", "σας", "Σας", "σας", "Σας")]
	[DataRow("Σ", "σ", "σ", "Σ", "σ", "Σ")]
	public void AWordFinalCapitalSigmaShouldLowercaseToFinalSigma(string input, string snake, string kebab, string pascal, string camel, string title)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(title, input.ToTitleCase());
	}

	[TestMethod]
	[DataRow("λόγος")]
	[DataRow("οδός σταθμός")]
	public void GreekWithFinalSigmaShouldConvertTheSameFromItsMacroCaseSpelling(string input)
	{
		Assert.AreEqual(input.ToSnakeCase(), input.ToMacroCase().ToSnakeCase());
	}

	// TextInfo.ToTitleCase leaves a word-initial ligature lowercase, so PascalCase and camelCase lost the
	// boundary before it: "the ﬁrst" and "theﬁrst" both became "Theﬁrst".
	[TestMethod]
	[DataRow("the \uFB01rst", "The First", "TheFirst", "theFirst")]
	[DataRow("my \uFB01le", "My File", "MyFile", "myFile")]
	[DataRow("new \uFB02ag", "New Flag", "NewFlag", "newFlag")]
	[DataRow("the \uFB03x", "The Ffix", "TheFfix", "theFfix")]
	[DataRow("an \uFB06ar", "An Star", "AnStar", "anStar")]
	[DataRow("\uFB01le name", "File Name", "FileName", "fileName")]
	[DataRow("the o\uFB03ce", "The O\uFB03ce", "TheO\uFB03ce", "theO\uFB03ce")]
	public void AWordStartingWithALigatureShouldBeTitleCased(string input, string title, string pascal, string camel)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(title, title.ToTitleCase());
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(input.ToSnakeCase().Split('_').Length, pascal.ToSnakeCase().Split('_').Length);
	}

	[TestMethod]
	public void AWordStartingWithALigatureShouldKeepItsBoundaryInCamelCase()
	{
		Assert.AreNotEqual("my\uFB01le".ToCamelCase(), "my \uFB01le".ToCamelCase());
		Assert.AreEqual("the_first", "the \uFB01rst".ToPascalCase().ToSnakeCase());
	}

	// "և" is the Armenian word for "and". Like the Latin ligatures it has no simple title case, so it
	// lost its word boundary in PascalCase and camelCase, unlike the two-letter spelling "եւ".
	[TestMethod]
	[DataRow("\u0535\u057D \u0587 \u0564\u0578\u0582", "\u0535\u057D \u0535\u0582 \u0534\u0578\u0582")]
	[DataRow("\uFB13 \u0561", "\u0544\u0576 \u0531")]
	[DataRow("\u0561 \uFB14", "\u0531 \u0544\u0565")]
	[DataRow("\u0561 \uFB15", "\u0531 \u0544\u056B")]
	[DataRow("\u0561 \uFB16", "\u0531 \u054E\u0576")]
	[DataRow("\u0561 \uFB17", "\u0531 \u0544\u056D")]
	public void AWordStartingWithAnArmenianLigatureShouldBeTitleCased(string input, string title)
	{
		Assert.AreEqual(title, input.ToTitleCase());
		string pascal = input.ToPascalCase();
		Assert.AreEqual(pascal, pascal.ToPascalCase());
		Assert.AreEqual(title.ToSnakeCase().Split('_').Length, pascal.ToSnakeCase().Split('_').Length);
	}

	[TestMethod]
	public void ArmenianAndShouldConvertLikeItsTwoLetterSpelling()
	{
		const string ligature = "\u0535\u057D \u0587 \u0564\u0578\u0582";
		const string twoLetters = "\u0535\u057D \u0565\u0582 \u0564\u0578\u0582";
		Assert.AreEqual(twoLetters.ToPascalCase(), ligature.ToPascalCase());
		Assert.AreEqual(twoLetters.ToCamelCase(), ligature.ToCamelCase());
		Assert.AreEqual("\u0565\u057D_\u0565\u0582_\u0564\u0578\u0582", ligature.ToPascalCase().ToSnakeCase());
	}

	// The scan once stepped by UTF-16 code unit, so after a letter outside the BMP it looked at the low
	// surrogate, which is not a letter, and took a ligature inside the word for the start of one.
	[TestMethod]
	public void ALigatureAfterALetterOutsideTheBmpShouldNotStartAWord()
	{
		const string input = "Hello \U0001D400\uFB01le";
		Assert.AreEqual(input, input.ToTitleCase());
		Assert.AreEqual("hello_\U0001D400\uFB01le", input.ToPascalCase().ToSnakeCase());
	}

	// Georgian has no title case: Unicode maps each Mkhedruli letter's title case to itself, and keeps
	// Mtavruli for all-caps text. TextInfo.ToTitleCase uses the uppercase mapping, so every word started
	// with a Mtavruli capital: "\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8" became "\u1C97\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8".
	[TestMethod]
	[DataRow("\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8", "\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8")]
	[DataRow("\u10D2\u10D0\u10DB\u10D0\u10E0\u10EF\u10DD\u10D1\u10D0 \u10DB\u10E1\u10DD\u10E4\u10DA\u10D8\u10DD", "\u10D2\u10D0\u10DB\u10D0\u10E0\u10EF\u10DD\u10D1\u10D0 \u10DB\u10E1\u10DD\u10E4\u10DA\u10D8\u10DD")]
	[DataRow("\u10FD\u10D0 \u10FF\u10D0", "\u10FD\u10D0 \u10FF\u10D0")]
	[DataRow("\u1C97\u1C91\u1C98\u1C9A\u1C98\u1CA1\u1C98", "\u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8")]
	[DataRow("hello \u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8 world", "Hello \u10D7\u10D1\u10D8\u10DA\u10D8\u10E1\u10D8 World")]
	public void GeorgianShouldKeepItsLowercaseLettersInTitleCase(string input, string expected)
	{
		Assert.AreEqual(expected, input.ToTitleCase());
		Assert.AreEqual(expected, expected.ToTitleCase());
	}

	// PascalCase and camelCase still write a Mtavruli capital at each Georgian word start. It is the only
	// mark of the boundary, so without it "\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8 \u10D4\u10DC\u10D0" could not convert back to two words.
	[TestMethod]
	public void GeorgianShouldKeepAMtavruliWordStartInPascalAndCamelCase()
	{
		const string input = "\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8 \u10D4\u10DC\u10D0";
		Assert.AreEqual("\u1CA5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8\u1C94\u10DC\u10D0", input.ToPascalCase());
		Assert.AreEqual("\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8\u1C94\u10DC\u10D0", input.ToCamelCase());
		Assert.AreEqual("\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8_\u10D4\u10DC\u10D0", input.ToPascalCase().ToSnakeCase());
		Assert.AreEqual("\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D8_\u10D4\u10DC\u10D0", input.ToCamelCase().ToSnakeCase());
	}

	[TestMethod]
	public void AWordStartingWithNApostropheShouldBeTitleCased()
	{
		Assert.AreEqual("Die \u02BCN Boek", "die \u0149 boek".ToTitleCase());
		Assert.AreEqual("die_\u02BCn_boek", "die \u0149 boek".ToPascalCase().ToSnakeCase());
	}

	// The "\u02BC" in "\u02BCN" is a modifier letter, which the splitter took for a caseless letter: it broke
	// between "\u02BC" and "N", and joined "\u02BC" to the word before it.
	[TestMethod]
	[DataRow("die \u0149 boek")]
	[DataRow("\u0149 boek")]
	[DataRow("\u0149id")]
	public void AWordStartingWithNApostropheShouldConvertToItself(string input)
	{
		string title = input.ToTitleCase();
		string pascal = input.ToPascalCase();
		Assert.AreEqual(title, title.ToTitleCase());
		Assert.AreEqual(pascal, pascal.ToPascalCase());
		Assert.HasCount(input.ToSnakeCase().Split('_').Length, pascal.ToSnakeCase().Split('_'));
	}

	// "\u0149" is deprecated; its recommended spelling is U+02BC followed by "n", which TextInfo.ToTitleCase
	// left lowercase. PascalCase and camelCase then had no capital at the word start, so "\u02BCn" joined
	// the word before it: "die \u02BCn boek" became "Die\u02BCnBoek" and snake_case "die\u02BCn_boek".
	[TestMethod]
	public void TheDecomposedNApostropheShouldConvertLikeThePrecomposedOne()
	{
		const string decomposed = "die \u02BCn boek";
		const string precomposed = "die \u0149 boek";
		Assert.AreEqual("Die\u02BCNBoek", decomposed.ToPascalCase());
		Assert.AreEqual(precomposed.ToPascalCase(), decomposed.ToPascalCase());
		Assert.AreEqual(precomposed.ToCamelCase(), decomposed.ToCamelCase());
		Assert.AreEqual(precomposed.ToTitleCase(), decomposed.ToTitleCase());
		Assert.AreEqual("die_\u02BCn_boek", decomposed.ToPascalCase().ToSnakeCase());
		Assert.AreEqual("die_\u02BCn_boek", decomposed.ToCamelCase().ToSnakeCase());
		Assert.AreEqual("die_\u02BCn_boek", decomposed.ToSnakeCase());
	}

	[TestMethod]
	[DataRow("die \u02BCn boek")]
	[DataRow("\u02BCn boek")]
	[DataRow("\u02BCn")]
	public void TheDecomposedNApostropheShouldConvertToItself(string input)
	{
		string title = input.ToTitleCase();
		string pascal = input.ToPascalCase();
		Assert.AreEqual(title, title.ToTitleCase());
		Assert.AreEqual(pascal, pascal.ToPascalCase());
		Assert.HasCount(input.ToSnakeCase().Split('_').Length, pascal.ToSnakeCase().Split('_'));
	}

	// U+02BC is also the Ukrainian apostrophe. Inside an all-caps word it is followed by a capital too, but
	// it does not open a word there: only the "\u02BCN" the converters write after a lowercase letter does.
	[TestMethod]
	[DataRow("\u041C\u02BC\u042F\u0421\u041E", "\u043C\u02BC\u044F\u0441\u043E", "\u041C\u02BC\u044F\u0441\u043E")]
	[DataRow("\u041F\u0406\u0414\u02BC\u0407\u0417\u0414", "\u043F\u0456\u0434\u02BC\u0457\u0437\u0434", "\u041F\u0456\u0434\u02BC\u0457\u0437\u0434")]
	public void AnAllCapsWordWithAModifierApostropheShouldStayOneWord(string input, string snake, string title)
	{
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(title, input.ToTitleCase());
		Assert.AreEqual(title, input.ToPascalCase());
		Assert.AreEqual(input, input.ToMacroCase());
		Assert.AreEqual(input, input.ToMacroCase().ToMacroCase());
		Assert.AreEqual(snake, snake.ToMacroCase().ToSnakeCase());
	}

	private static readonly Func<string, string>[] Converters =
	[
		CaseConverter.ToTitleCase,
		CaseConverter.ToPascalCase,
		CaseConverter.ToCamelCase,
		CaseConverter.ToSnakeCase,
		CaseConverter.ToKebabCase,
		CaseConverter.ToMacroCase,
	];

	[TestMethod]
	[DataRow("\u00DF", DisplayName = "sharp s")]
	[DataRow("\u0138", DisplayName = "kra")]
	[DataRow("\U0001D4EA", DisplayName = "mathematical script a")]
	public void LongRunOfLowercaseWithNoUppercaseConvertsInLinearTime(string unit)
	{
		// Each of these survives ToUpperInvariant unchanged. A word-boundary scan over the whole run at
		// every code point made 16,000 of them take ~17 s; linear work takes a few milliseconds.
		string run = string.Concat(Enumerable.Repeat(unit, 16000));

		AssertConvertsQuickly(run);
		AssertConvertsQuickly(new string('A', 16000) + run + "a");
	}

	private static void AssertConvertsQuickly(string input)
	{
		foreach (Func<string, string> convert in Converters)
		{
			System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
			_ = convert(input);
			stopwatch.Stop();

			Assert.IsLessThan(TimeSpan.FromSeconds(2), stopwatch.Elapsed, $"{convert.Method.Name} took {stopwatch.Elapsed} on {input.Length} chars.");
		}
	}

	[TestMethod]
	[DataRow("ms \u01C4", "Ms\u01C5", "ms\u01C5")]
	[DataRow("Ljubljana \u01C8ubljana", "Ljubljana\u01C8ubljana", "ljubljana\u01C8ubljana")]
	[DataRow("dobar \u01CBegoš", "Dobar\u01CBegoš", "dobar\u01CBegoš")]
	[DataRow("a \u01F2ar", "A\u01F2ar", "a\u01F2ar")]
	public void AWordStartingWithATitlecaseDigraphShouldKeepItsBoundary(string input, string pascal, string camel)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(pascal, pascal.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(camel, camel.ToCamelCase());
		Assert.AreEqual(input.ToSnakeCase(), pascal.ToSnakeCase());
	}

	[TestMethod]
	public void ACamelHumpAtATitlecaseDigraphShouldStartANewWord() =>
		Assert.AreEqual("ms_\u01C6", "ms\u01C5".ToSnakeCase());

	[TestMethod]
	public void ATitlecaseDigraphFollowedByCapitalsShouldStayInOneWord()
	{
		Assert.AreEqual("\u01C6emal", "\u01C5EMAL".ToSnakeCase());
		Assert.AreEqual("\u01C4EMAL", "\u01C5EMAL".ToMacroCase());
		Assert.AreEqual("\u01C5emal", "\u01C5EMAL".ToTitleCase());
		Assert.AreEqual("\u01C6emal", "\u01C5EMAL".ToKebabCase());
	}

	[TestMethod]
	[DataRow("\u01C5EMAL", true)]
	[DataRow("\u01C4EMAL", true)]
	[DataRow("\u01C5emal", false)]
	[DataRow("\u01C5", false)]
	[DataRow("A\u01C5", false)]
	public void IsAllCapsShouldCountATitlecaseDigraphBeforeACapitalAsCaps(string input, bool expected) =>
		Assert.AreEqual(expected, input.IsAllCaps());

	[TestMethod]
	[DataRow("DON'Ts", "Donts", "donts", "donts", "donts", "DONTS")]
	[DataRow("DON\u2019Ts", "Donts", "donts", "donts", "donts", "DONTS")]
	[DataRow("CAN'Ts", "Cants", "cants", "cants", "cants", "CANTS")]
	[DataRow("ABC'Ds", "Abcds", "abcds", "abcds", "abcds", "ABCDS")]
	[DataRow("the DOs and DON'Ts", "TheDosAndDonts", "theDosAndDonts", "the_dos_and_donts", "the-dos-and-donts", "THE_DOS_AND_DONTS")]
	public void AContractionPluralAfterACapitalRunShouldStayOneWord(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(snake, input.ToTitleCase().ToSnakeCase());
	}

	[TestMethod]
	[DataRow("a'\u01C5emal", "A\u01C6emal", "a\u01C6emal", "a\u01C6emal", "a\u01C6emal", "A\u01C4EMAL")]
	[DataRow("a'D\u017Eemal", "Ad\u017Eemal", "ad\u017Eemal", "ad\u017Eemal", "ad\u017Eemal", "AD\u017DEMAL")]
	[DataRow("l'\u01C8ubljana", "L\u01C9ubljana", "l\u01C9ubljana", "l\u01C9ubljana", "l\u01C9ubljana", "L\u01C7UBLJANA")]
	[DataRow("l\u2019\u01C8ubljana", "L\u01C9ubljana", "l\u01C9ubljana", "l\u01C9ubljana", "l\u01C9ubljana", "L\u01C7UBLJANA")]
	public void ATitlecaseDigraphAfterAnApostropheShouldStayInTheWord(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
		Assert.AreEqual(snake, input.ToPascalCase().ToSnakeCase());
	}

	[TestMethod]
	[DataRow("\u26A0\uFE0F warning", "Warning", "warning", "warning", "warning", "WARNING")]
	[DataRow("I \u2764\uFE0F NY", "INy", "iNy", "i_ny", "i-ny", "I_NY")]
	[DataRow("\u2714\uFE0F done", "Done", "done", "done", "done", "DONE")]
	[DataRow("love\u2764\uFE0Fyou", "LoveYou", "loveYou", "love_you", "love-you", "LOVE_YOU")]
	[DataRow("\u2764\uFE0E text", "Text", "text", "text", "text", "TEXT")]
	[DataRow("\u0301accent", "Accent", "accent", "accent", "accent", "ACCENT")]
	public void AMarkWhoseBaseIsDroppedShouldBeDroppedWithIt(string input, string pascal, string camel, string snake, string kebab, string macro)
	{
		Assert.AreEqual(pascal, input.ToPascalCase());
		Assert.AreEqual(camel, input.ToCamelCase());
		Assert.AreEqual(snake, input.ToSnakeCase());
		Assert.AreEqual(kebab, input.ToKebabCase());
		Assert.AreEqual(macro, input.ToMacroCase());
	}

	[TestMethod]
	[DataRow("1\uFE0F\u20E3 step", "1\uFE0F\u20E3_step")]
	[DataRow("cafe\u0301 menu", "cafe\u0301_menu")]
	[DataRow("\u0915\u093F\u0924\u093E\u092C", "\u0915\u093F\u0924\u093E\u092C")]
	public void AMarkAfterAKeptLetterOrDigitShouldStillBeKept(string input, string snake) =>
		Assert.AreEqual(snake, input.ToSnakeCase());
}
