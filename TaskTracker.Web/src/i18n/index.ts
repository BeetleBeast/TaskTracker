// Every text the app says, in the language of this start. English (en/) is the source; nl/ and fr/ are typed
// against it, so a text missing there fails `npm run check`.

import { en } from './en'
import { fr } from './fr'
import { language } from './language'
import { nl } from './nl'

export type Catalogue = typeof en

export const t: Catalogue = { en, nl, fr }[language]
