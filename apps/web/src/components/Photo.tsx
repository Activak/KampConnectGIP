import type { Photo as PhotoData } from "../data/content";

type PhotoProps = {
    photo: PhotoData;
    /** Hoe breed de foto ongeveer getoond wordt; de browser kiest dan 800px of 1600px. */
    sizes: string;
    className?: string;
    /** Foto's boven de vouw niet lui laden. */
    eager?: boolean;
};

/** Responsieve foto: kleine versie voor telefoons, grote voor brede schermen. */
const Photo = ({ photo, sizes, className = "", eager = false }: PhotoProps) => (
    <img
        className={className}
        src={`${photo.src}.jpg`}
        srcSet={`${photo.src}-800.jpg 800w, ${photo.src}.jpg 1600w`}
        sizes={sizes}
        alt={photo.alt}
        width={1600}
        height={1067}
        loading={eager ? "eager" : "lazy"}
        decoding="async"
    />
);

export default Photo;
