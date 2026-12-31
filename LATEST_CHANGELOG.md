## v1.9.6 (patch)

Changes since v1.9.5:

- Document that one letter after a digit splits off when MACRO_CASE is converted again [patch] (Claude)
- Split the restore loops out of TitleCaseKeepingTypographicApostrophes (Claude)
- Move the Georgian tests away from the U+02BC tests (Claude)
- Leave Georgian words lowercase in Title Case [patch] (Claude)
- Title-case the n of a word-initial U+02BC n, like the precomposed one [patch] (Claude)
- ci: call the shared Update SDKs workflow instead of the inline script (#185) (matt-edmondson)
- Keep a plural acronym whole before a contraction [patch] (#160) (matt-edmondson)
- Keep subscript, superscript, circled and fraction numbers, and split them like digits [patch] (#173) (matt-edmondson)

