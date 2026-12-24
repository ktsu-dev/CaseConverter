## v1.9.5 (patch)

Changes since v1.9.4:

- Document that one letter after a digit splits off when MACRO_CASE is converted again [patch] (Claude)
- Split the restore loops out of TitleCaseKeepingTypographicApostrophes (Claude)
- Move the Georgian tests away from the U+02BC tests (Claude)
- Leave Georgian words lowercase in Title Case [patch] (Claude)
- Title-case the n of a word-initial U+02BC n, like the precomposed one [patch] (Claude)
- ci: call the shared Update SDKs workflow instead of the inline script (#185) (matt-edmondson)
- Keep a plural acronym whole before a contraction [patch] (#160) (matt-edmondson)
- Keep subscript, superscript, circled and fraction numbers, and split them like digits [patch] (#173) (matt-edmondson)
- Keep an all-caps word with a modifier apostrophe whole [patch] (#178) (matt-edmondson)
- Split an all-caps suffix after a single capital after a digit like a lowercase one [patch] (#179) (matt-edmondson)
- Drop a combining mark whose base was replaced with a space [patch] (#181) (matt-edmondson)

