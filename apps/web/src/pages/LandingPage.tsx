import { Link } from "react-router";
import { BellRing, Image as ImageIcon, MessageCircleHeart } from "lucide-react";
import { campDay, faqs, features, photos, plans, roles, steps } from "../data/content";
import { dashboardLinks } from "../config";
import StartButton from "../components/StartButton";
import Showcase from "../components/Showcase";
import Photo from "../components/Photo";
import { CheckIcon } from "../components/Icons";
import "./LandingPage.css";

/** "Landingspage" uit Figma (pagina KampConnect WEB). */
const LandingPage = () => (
    <>
        {/* ---------- Intro ---------- */}
        <section className="hero" aria-labelledby="hero-title">
            <div className="container hero__inner">
                <p className="hero__badge">Communicatie voor kampen</p>
                <h1 id="hero-title" className="hero__title">
                    KampConnect bundelt al je communicatiekanalen op één plaats
                </h1>
                <p className="hero__lead">
                    Verbind ouders, kantoor, camp leaders, animatoren en kinderen. Koppel chats, aankondigingen,
                    e-mail en pushberichten rechtstreeks aan specifieke kampen.
                </p>
                <div className="hero__actions">
                    <StartButton />
                    <Link className="btn btn--light" to={{ hash: "#features" }}>Bekijk features</Link>
                </div>
                <ul className="hero__facts">
                    <li>Web, iOS en Android</li>
                    <li>AVG-proof</li>
                    <li>Gratis starten</li>
                </ul>
            </div>
        </section>

        <Showcase />

        {/* ---------- Waarom KampConnect? ---------- */}
        <section id="features" className="section" aria-labelledby="features-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="features-title" className="section__title">Waarom KampConnect?</h2>
                    <p className="section__intro">Alles wat je nodig hebt om iedereen rond je kamp op de hoogte te houden.</p>
                </header>
                <ul className="card-grid">
                    {features.map(f => (
                        <li key={f.title} className="card feature-card" data-reveal>
                            <span className="check"><f.icon size={26} strokeWidth={1.8} aria-hidden="true" /></span>
                            <div>
                                <h3 className="card__title">{f.title}</h3>
                                <p className="card__text">{f.text}</p>
                            </div>
                        </li>
                    ))}
                </ul>
            </div>
        </section>

        {/* ---------- Zo werkt het ---------- */}
        <section className="section section--soft" aria-labelledby="stappen-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="stappen-title" className="section__title">Zo werkt het</h2>
                    <p className="section__intro">In drie stappen communiceer je met iedereen rond je kamp.</p>
                </header>
                <ol className="steps">
                    {steps.map((s, i) => (
                        <li key={s.title} className="steps__item" data-reveal>
                            <span className="steps__number" aria-hidden="true">{i + 1}</span>
                            <h3 className="card__title">{s.title}</h3>
                            <p className="card__text">{s.text}</p>
                        </li>
                    ))}
                </ol>
            </div>
        </section>

        {/* ---------- Uitgelicht: ouders ---------- */}
        <section className="section" aria-labelledby="ouders-title">
            <div className="container section__inner spotlight">
                <div className="spotlight__media" data-reveal>
                    <Photo photo={photos.ouderGsm} sizes="(max-width: 900px) 100vw, 50vw" className="spotlight__photo" />
                </div>
                <div className="spotlight__text" data-reveal>
                    <p className="eyebrow">Voor ouders</p>
                    <h2 id="ouders-title" className="section__title section__title--left">Altijd weten hoe het op kamp gaat</h2>
                    <p className="section__intro">
                        Geen losse WhatsApp-groepen of gemiste e-mails meer. Ouders krijgen alles over het kamp van hun kind
                        op één plaats, via het kanaal dat zij kiezen.
                    </p>
                    <ul className="spotlight__list">
                        <li><span className="check check--small"><BellRing size={16} aria-hidden="true" /></span>Meldingen bij nieuwe aankondigingen</li>
                        <li><span className="check check--small"><ImageIcon size={16} aria-hidden="true" /></span>Gemodereerde foto’s van de eigen groep</li>
                        <li><span className="check check--small"><MessageCircleHeart size={16} aria-hidden="true" /></span>Rechtstreeks contact met kantoor</li>
                    </ul>
                </div>
            </div>
        </section>

        {/* ---------- Gemaakt voor iedereen ---------- */}
        <section id="rollen" className="section section--soft" aria-labelledby="rollen-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="rollen-title" className="section__title">Gemaakt voor iedereen</h2>
                    <p className="section__intro">Elke rol ziet precies wat hij nodig heeft, niet meer en niet minder.</p>
                </header>
                <ul className="card-grid card-grid--centered">
                    {roles.map(r => (
                        <li key={r.title} className="card role-card" data-reveal>
                            <h3 className="card__title">{r.title}</h3>
                            <p className="card__text">{r.text}</p>
                        </li>
                    ))}
                </ul>
            </div>
        </section>

        {/* ---------- Een kampdag ---------- */}
        <section className="section" aria-labelledby="kampdag-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="kampdag-title" className="section__title">Een kampdag met KampConnect</h2>
                    <p className="section__intro">Jullie maken het kamp, KampConnect zorgt dat iedereen mee is.</p>
                </header>
                <ol className="day">
                    {campDay.map(m => (
                        <li key={m.time} className="day__item" data-reveal>
                            <Photo photo={m.photo} sizes="(max-width: 900px) 100vw, 33vw" className="day__photo" />
                            <p className="day__time"><time>{m.time}</time></p>
                            <h3 className="card__title">{m.title}</h3>
                            <p className="card__text">{m.text}</p>
                        </li>
                    ))}
                </ol>
            </div>
        </section>

        {/* ---------- Prijzen ---------- */}
        <section id="prijzen" className="section section--soft" aria-labelledby="prijzen-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="prijzen-title" className="section__title">Prijzen</h2>
                    <p className="section__intro">Start gratis en groei mee met je organisatie.</p>
                </header>
                <ul className="card-grid card-grid--stretch">
                    {plans.map(p => (
                        <li key={p.id} className={`card plan-card ${p.highlighted ? "plan-card--highlighted" : ""}`} data-reveal>
                            {p.highlighted && <p className="plan-card__badge">Populair</p>}
                            <h3 className="card__title">{p.name}</h3>
                            <p className="plan-card__price">
                                {p.price} <span>{p.priceNote}</span>
                            </p>
                            <p className="card__text">{p.description}</p>
                            <ul className="plan-card__features">
                                {p.features.map(f => (
                                    <li key={f}>
                                        <span className="check check--small"><CheckIcon size={16} /></span>
                                        {f}
                                    </li>
                                ))}
                            </ul>
                            {p.id === "koepel" ? (
                                <Link className="btn btn--light plan-card__cta" to="/colofon">{p.cta}</Link>
                            ) : (
                                <a
                                    className={`btn ${p.highlighted ? "btn--primary" : "btn--light"} plan-card__cta`}
                                    href={dashboardLinks.register}
                                >
                                    {p.cta}
                                </a>
                            )}
                        </li>
                    ))}
                </ul>
            </div>
        </section>

        {/* ---------- FAQ ---------- */}
        <section id="faq" className="section" aria-labelledby="faq-title">
            <div className="container section__inner">
                <header className="section__head">
                    <h2 id="faq-title" className="section__title">Veelgestelde vragen</h2>
                    <p className="section__intro">
                        Staat je vraag er niet tussen? Onze contactgegevens vind je in het <Link to="/colofon">colofon</Link>.
                    </p>
                </header>
                <div className="faq">
                    {faqs.map(f => (
                        <details key={f.question} className="card faq__item">
                            <summary>
                                <h3>{f.question}</h3>
                                <span className="faq__arrow">
                                    <img src="/collapsed-arrow.svg" alt="" width={20} height={20} />
                                </span>
                            </summary>
                            <p className="card__text">{f.answer}</p>
                        </details>
                    ))}
                </div>
            </div>
        </section>

        {/* ---------- Afsluitende call-to-action ---------- */}
        <section className="section" aria-labelledby="cta-title">
            <div className="container section__inner">
                <div className="cta" data-reveal>
                    <Photo photo={photos.kampvuur} sizes="(max-width: 900px) 100vw, 1600px" className="cta__photo" />
                    <h2 id="cta-title">Klaar om je kampcommunicatie te bundelen?</h2>
                    <p>Maak in een paar minuten je organisatie aan en nodig je team uit.</p>
                    <a className="btn cta__button" href={dashboardLinks.register}>
                        Gratis starten <span className="btn__arrow" aria-hidden="true">→</span>
                    </a>
                </div>
            </div>
        </section>
    </>
);

export default LandingPage;
