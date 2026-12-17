import { Bell, CheckCheck, ChevronLeft, Megaphone, Plus, SendHorizontal, Signal, Wifi } from "lucide-react";
import { photos } from "../data/content";
import Photo from "./Photo";
import "./Showcase.css";

/**
 * Beeld onder de intro: een kampfoto met daarover een telefoon die toont hoe KampConnect
 * eruitziet. De telefoon is gewone HTML/CSS (geen screenshot), dus scherp op elk scherm.
 * Voor schermlezers is het één afbeelding met een beschrijving.
 */
const Showcase = () => (
    <div className="showcase container" data-reveal>
        <div className="showcase__stage">
            <Photo photo={photos.kampGroep} sizes="(max-width: 900px) 100vw, 1600px" className="showcase__photo" eager />

            <div
                className="showcase__phone"
                role="img"
                aria-label="Voorbeeld van de KampConnect-app: een aankondiging over het vertrek van de bus, een foto van de eerste kampdag en een reactie van een ouder."
            >
                <div className="phone" aria-hidden="true">
                    <div className="phone__screen">
                        <div className="phone__status">
                            <span className="phone__time">9:41</span>
                            <span className="phone__island" />
                            <span className="phone__indicators">
                                <Signal size={13} strokeWidth={2.5} />
                                <Wifi size={13} strokeWidth={2.5} />
                                <span className="phone__battery"><span /></span>
                            </span>
                        </div>
                        <div className="phone__header">
                            <ChevronLeft size={18} className="phone__back" />
                            <span className="phone__avatar">KZ</span>
                            <span>
                                <strong>Kamp Zonnedorp</strong>
                                <small>Groep Bevers · 24 ouders</small>
                            </span>
                        </div>
                        <div className="phone__body">
                            <p className="phone__day">Vandaag</p>
                            <div className="msg msg--announce">
                                <span className="msg__label"><Megaphone size={14} /> Aankondiging</span>
                                De bus vertrekt morgen om 10:30 aan de kerk. Vergeet de identiteitskaart niet!
                            </div>
                            <div className="msg">
                                <span className="msg__author">Leiding · Sarah</span>
                                <Photo photo={photos.kampGroep} sizes="220px" className="msg__photo" />
                                Eerste dag zit erop, iedereen is moe maar blij!
                                <span className="msg__meta"><CheckCheck size={14} /> Gelezen door 21</span>
                            </div>
                            <div className="msg msg--own">
                                Super, bedankt voor de foto’s!
                            </div>
                        </div>
                        <div className="phone__composer">
                            <Plus size={18} className="phone__composer-plus" />
                            <span className="phone__input">Bericht aan Bevers…</span>
                            <span className="phone__send"><SendHorizontal size={14} /></span>
                        </div>
                        <div className="phone__home" />
                    </div>
                </div>
            </div>

            <div className="showcase__toast" aria-hidden="true">
                <span className="showcase__toast-icon"><Bell size={18} /></span>
                <span>
                    <strong>Nieuwe foto’s van Bevers</strong>
                    <small>KampConnect · nu</small>
                </span>
            </div>
        </div>
    </div>
);

export default Showcase;
