import type { ReactNode } from 'react'
import { legalContact, privacyLastUpdated } from '@/lib/legal'

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="mt-8">
      <h2 className="font-semibold">{title}</h2>
      <div className="mt-2 grid gap-2 text-muted-foreground">{children}</div>
    </section>
  )
}

export function PrivacyPage() {
  return (
    <article className="max-w-2xl py-12">
      <h1 className="text-3xl font-semibold">Privacy policy</h1>
      <p className="mt-1 text-sm text-muted-foreground">
        Datenschutzerklärung · last updated {privacyLastUpdated}
      </p>

      <Section title="1. In short">
        <p>
          OrderFlow is a portfolio project with a public demo. The demo is built to collect no
          personal data: there is no sign-up, no cookies, no tracking and no analytics. Visitors use
          shared sample accounts.
        </p>
      </Section>

      <Section title="2. Who is responsible">
        <p>
          {legalContact.name}. Email:{' '}
          <a href={`mailto:${legalContact.email}`} className="text-foreground underline">
            {legalContact.email}
          </a>
        </p>
      </Section>

      <Section title="3. Hosting and technical data">
        <p>
          The website runs on Microsoft Azure (Microsoft Ireland Operations Ltd.). The application
          and its database are hosted in the EU (Sweden). The website files are hosted with Azure
          Static Web Apps in the USA. Microsoft is certified under the EU-U.S. Data Privacy
          Framework.
        </p>
        <p>
          When you open the website, your browser sends technical data such as your IP address and
          the time of the request. This is needed to deliver the website and keep it secure. The
          application uses your IP address only in memory, for one minute, to limit repeated sign-in
          attempts, and does not store it. Microsoft, as our hosting provider, may process it
          briefly in its technical logs under its data processing agreement. Application logs
          contain technical IDs only, never emails, addresses or locations.
        </p>
        <p>
          Legal basis: Art. 6 (1) (f) GDPR, our legitimate interest in a secure, working website.
        </p>
      </Section>

      <Section title="4. Demo accounts">
        <p>
          Demo orders use sample addresses, and the demo courier uses a sample location in Berlin.
          Fields where text could be typed are locked in the demo. Demo data is reset regularly.
        </p>
      </Section>

      <Section title="5. Storage in your browser">
        <p>
          The website keeps your sign-in session and your cart in your browser's local storage. This
          is strictly necessary for the website to work (§ 25 (2) TDDDG), so no consent is needed.
          Signing out removes the session and the cart.
        </p>
      </Section>

      <Section title="6. Your rights">
        <p>
          You have the right to access, correct and delete your data, to restrict or object to its
          processing, and to data portability. You can also complain to a data protection authority,
          for example the Berlin Commissioner for Data Protection and Freedom of Information
          (Berliner Beauftragte für Datenschutz und Informationsfreiheit).
        </p>
      </Section>
    </article>
  )
}
