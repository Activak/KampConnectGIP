import { Link } from "react-router";

const NotFoundPage = () => (
    <section className="hero" aria-labelledby="notfound-title">
        <div className="container hero__inner">
            <p className="hero__badge">404</p>
            <h1 id="notfound-title" className="hero__title">Deze pagina bestaat niet</h1>
            <p className="hero__lead">De link is misschien verouderd, of er zit een typfout in het adres.</p>
            <div className="hero__actions">
                <Link className="btn btn--primary" to="/">Naar de startpagina</Link>
            </div>
        </div>
    </section>
);

export default NotFoundPage;
